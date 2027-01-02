"""Turn each completed rendered run into one or more contiguous MP4s and a preview."""
import gzip
import hashlib
import shutil
import struct
import subprocess
import sys
import tempfile
import zlib
from pathlib import Path

from browser_encoder import encode as chrome_encode

WIDTH, HEIGHT, FPS = 1280, 720, 15
PART = 20 * FPS
TESTS = (
    "StartGameFromTitleActivatesGameScene",
    "TitleShowsBuildVersion",
    "MimicRevealsOnlyWhenCatApproachesAndLooks",
    "EarlyArrivalDoesNotSkipTheOpeningOrSpawnTheClerkInView",
    "DoorGuidesOnceAndFirstFootprintRestoresControl",
    "DoorKeepsExistingGazeAndToyDoesNotRequireFollowingFootprints",
    "HiddenMagicRepelsOnlyTheSuspiciousCustomerAndAwardsExperience",
    "SeenMagicEjectsCatAndRearDoorAllowsRetry",
    "StayingOutsideLetsTheCustomerReachTheClerk",
    "ShoppingClerkWorkAndConcealedMagicLeadToDawn",
    "WrongTargetIsCarriedOutWhileAMonsterKeepsApproaching",
    "VisibleMagicFillsGaugeAndClerkCarriesCatBeforeRearReturn",
    "CanWalkFromParkingLotThroughEntranceButNotThroughBackWall",
    "CatCanWalkUnderShelfAndStopsAtBackWall",
    "PatrolHighlightsNextPointAndRestartsAfterResolution",
    "PatrolAnomaliesResolveInOrderAndNoMoreAreScheduled",
    "FridgeCueAndFirstHintLeadToLeftPawRepair",
    "DoorOpensAndClosesBeforeContinuousAbsenceResolvesAnomaly",
    "ParkingLightFlickersAndSafeDwellRestoresAmbience",
    "OutdoorAmbienceFadesAtDoorAndMutesUntilAnomalyResolves",
    "DawnBrightensStoreAndEndingButtonReturnsToTitle",
    "ShiftRunsFromTitleThroughAllAnomaliesToDawn",
    "IdleShiftReachesDawnAndShowsEnding",
    "ResolvingFridgeDoesNotChangeClockRate",
    "UnresolvedFridgeIsClearedAtDawn",
    "EmployeeAtCheckoutShowsDamageAndDeath",
    "MonsterApproachesEmployeeAndSpawnsSoonerDuringNeglect",
    "PunchRepelsAnAttackingMonsterAndStopsDamage",
    "LethalAttackShowsGameOverInsteadOfDawn",
    "ExpandedShiftSurvivesAttackAndReachesDawn",
    "ExpandedShiftUnopposedAttackEndsInGameOver",
)


def read_frame(path):
    pixels = gzip.decompress(path.read_bytes())
    if len(pixels) != WIDTH * HEIGHT * 4:
        raise ValueError(f"Invalid frame size: {path}")
    return pixels


def png(pixels):
    def chunk(name, data):
        return struct.pack(">I", len(data)) + name + data + struct.pack(">I", zlib.crc32(name + data))

    stride = WIDTH * 4
    rows = b"".join(b"\0" + pixels[y * stride:(y + 1) * stride] for y in reversed(range(HEIGHT)))
    header = struct.pack(">IIBBBBB", WIDTH, HEIGHT, 8, 6, 0, 0, 0)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + chunk(b"IDAT", zlib.compress(rows)) + chunk(b"IEND", b"")


def ffmpeg_encode(frames, dest):
    cmd = ["ffmpeg", "-v", "error", "-f", "rawvideo", "-pixel_format", "rgba", "-video_size",
           f"{WIDTH}x{HEIGHT}", "-framerate", str(FPS), "-i", "-", "-vf", "vflip", "-an",
           "-c:v", "libx264", "-pix_fmt", "yuv420p", "-movflags", "+faststart", str(dest)]
    with subprocess.Popen(cmd, stdin=subprocess.PIPE) as encoder:
        for frame in frames:
            encoder.stdin.write(read_frame(frame))
        encoder.stdin.close()
        if encoder.wait() != 0:
            raise RuntimeError("ffmpeg encoding failed")


def encode_part(frames, dest):
    if shutil.which("ffmpeg") and "libx264" in subprocess.check_output(
            ["ffmpeg", "-hide_banner", "-encoders"], text=True):
        ffmpeg_encode(frames, dest)
    else:
        browser = shutil.which("google-chrome") or shutil.which("chromium")
        if not browser:
            raise RuntimeError("No preinstalled H.264 encoder found (ffmpeg or Chrome)")
        chrome_encode(browser, frames, dest, WIDTH, HEIGHT, FPS)
    info = subprocess.check_output([
        "mediainfo", "--Inform=Video;%Width%|%Height%|%FrameCount%|%FrameRate%|%Format%", str(dest)
    ], text=True).strip()
    if info != f"{WIDTH}|{HEIGHT}|{len(frames)}|{FPS:.3f}|AVC":
        raise ValueError(f"Unexpected encoded video: {info}")


def preflight():
    with tempfile.TemporaryDirectory() as directory:
        path = Path(directory)
        frames = []
        for index in range(3):
            frame = path / f"{index}.rgba.gz"
            data = bytes((index * 64, 16, 32, 255)) * (WIDTH * HEIGHT)
            frame.write_bytes(gzip.compress(data, compresslevel=1))
            frames.append(frame)
        encode_part(frames, path / "check.mp4")
        print("Preinstalled encoder produced readable 1280x720 H.264 at 15 fps.")


def export(source, output):
    frames = sorted(source.glob("*.rgba.gz"))
    result = (source / "result").read_text()
    if result != "passed":
        raise ValueError(f"Incomplete test recording: {source.name}: {result}")
    if not 2 <= len(frames) <= 60 * FPS or any(f.name != f"{i:04}.rgba.gz" for i, f in enumerate(frames)):
        raise ValueError(f"Frame sequence missing or too long: {source.name}")
    # A static screen or boot frame alone is not a useful recording.
    preview_index = int((source / "preview").read_text())
    if not 0 <= preview_index < len(frames):
        raise ValueError("Representative frame is outside the recorded interval")
    preview = read_frame(frames[preview_index])
    if len(set(preview[::4])) < 2:
        raise ValueError(f"Blank representative frame: {source.name}")
    signatures = {hashlib.sha256(read_frame(f)[::64]).digest() for f in frames[::3]}
    if len(signatures) < 2:
        raise ValueError(f"Static recording: {source.name}")

    for start in range(0, len(frames), PART):
        suffix = f"-part{start // PART + 1:02}" if len(frames) > PART else ""
        dest = output / (source.name + suffix + ".mp4")
        part = frames[start:start + PART]
        encode_part(part, dest)
        print(f"{dest.name}: frames {start}..{start + len(part) - 1}, {len(part) / FPS:.2f}s")
    (output / (source.name + ".png")).write_bytes(png(preview))
    excerpt = source / "footprint-excerpt"
    if excerpt.exists():
        view, start_text, end_text = excerpt.read_text().split()
        start, end = int(start_text), int(end_text)
        if view not in ("player", "overhead") or not (0 <= start < end <= len(frames)) or not (2 <= end - start <= PART):
            raise ValueError(f"Invalid footprint excerpt: {source.name}")
        selected = frames[start:end]
        signatures = {hashlib.sha256(read_frame(frame)).digest() for frame in selected[::3]}
        if len(signatures) < 2:
            raise ValueError(f"Static footprint excerpt: {source.name}")
        dest = output / f"{source.name}-footprints-{view}.mp4"
        encode_part(selected, dest)
        print(f"{dest.name}: frames {start}..{end - 1}, {len(selected) / FPS:.2f}s")
        if view == "overhead":
            all_six = int((source / "footprint-overhead-preview").read_text())
            if not start <= all_six < end - 1:
                raise ValueError(f"Overhead review frame is outside the excerpt: {source.name}")
            for index, label in ((all_six, "all-six"), (end - 1, "after-fade")):
                still = output / f"{source.name}-footprints-{view}-{label}.png"
                still.write_bytes(png(read_frame(frames[index])))
                print(f"{still.name}: frame {index}")



if __name__ == "__main__":
    if sys.argv[1:] == ["--preflight"]:
        preflight()
        sys.exit(0)
    root, output = map(Path, sys.argv[1:])
    output.mkdir(parents=True)
    failed = False
    for test in TESTS:
        try:
            with tempfile.TemporaryDirectory(dir=output.parent) as directory:
                staging = Path(directory)
                export(root / test, staging)
                for file in staging.iterdir():
                    if file.suffix.lower() in (".mp4", ".png") and file.is_file() and not file.is_symlink():
                        file.rename(output / file.name)
        except (OSError, ValueError, RuntimeError, subprocess.SubprocessError) as error:
            print(f"{test}: {error}", file=sys.stderr)
            failed = True
    sys.exit(int(failed))
