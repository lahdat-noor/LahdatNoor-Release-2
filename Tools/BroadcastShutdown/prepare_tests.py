"""Build offline harness inputs from production methods; no Unity scene or network is opened."""
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent


def method(source, name):
    """Extract a method while ignoring braces in strings and comments."""
    match = re.search(r"^    (?:public|private) (?:static )?(?:IEnumerator|System.Collections.IEnumerator|void|bool) " + name + r"\(", source, re.M)
    if not match:
        raise ValueError(name)
    start = source.index("{", match.start())
    depth = 0
    token = re.compile(r'//[^\n]*|/\*.*?\*/|@"(?:""|[^"])*"|"(?:\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\'|[{}]', re.S)
    for item in token.finditer(source, start):
        if item[0] == "{":
            depth += 1
        elif item[0] == "}":
            depth -= 1
            if depth == 0:
                return source[match.start():item.end()]
    raise ValueError("Unclosed method " + name)


manager = (ROOT / "Assets/Authentication/Scripts/Broadcast/ImamBroadcastSessionManager.cs").read_text(encoding="utf-8-sig")
capture = (ROOT / "Assets/Authentication/Scripts/STT/ImamAudioCaptureManager.cs").read_text(encoding="utf-8-sig")
methods = ["OnApplicationPause", "PrayerTimeButtonVisualLoop", "UpdateBroadcastReadinessStatus", "IsPrayerReadyForBroadcastStatus", "IsMicrophoneReadyForBroadcastStatus", "StartBroadcastAfterMicrophonePermission", "StopBroadcastByImam", "StopBroadcast", "StopBroadcastAndWait", "StopBroadcastForSceneExit", "StopBroadcastForSceneExitInternal",
           "StartBroadcastAfterAccountCheck", "CheckAccountBroadcastAvailability", "StartBroadcastCoroutine", "CreateNewBroadcastSession",
           "RecordActivatedBroadcastId", "RestoreStartUIAfterFailedStart"]
generated = "using System; using System.Collections; using UnityEngine; using UnityEngine.Networking;\n"
generated += "public partial class ImamBroadcastSessionManager {\n" + "\n".join(method(manager, x) for x in methods) + "\n}\n"
# Exercise the real entry guard without invoking hardware or constructing a new audio session.
start_method = method(manager, "StartBroadcastInternal")
guard = start_method[start_method.index("{") + 1:start_method.index("        if (requireScheduledPrayerTime")]
generated += "public partial class ImamBroadcastSessionManager { public void TryStartGuardForTest() {\n" + guard + "Harness.StartRequests++; } }\n"
methods = ["StopServerQuranPublishing", "WaitForServerQuranPublishingStop", "StopServerQuranPublishingAndComplete", "StopServerQuranPublishingRequest"]
generated += "public partial class ImamAudioCaptureManager {\n" + "\n".join(method(capture, x) for x in methods) + "\n}\n"
ui = (ROOT / "Assets/Authentication/Scripts/Global/GlobalUIManager.cs").read_text(encoding="utf-8-sig")
generated += "public partial class GlobalUIManager {\n" + "\n".join(method(ui, x) for x in ["ShowTransientWarning", "HideTransientWarning"]) + "\n}\n"
(HERE / "GeneratedMethods.cs").write_text(generated, encoding="utf-8")

# Use Unity's current references and compiler settings without touching Unity build outputs.
rsp_path = next((ROOT / "Library/Bee/artifacts").glob("*/Assembly-CSharp.rsp"))
lines = [line for line in rsp_path.read_text().splitlines()
         if not line.startswith(("-out:", "-refout:", "-analyzer:", "/analyzer:", "-additionalfile:", "/additionalfile:"))]
partial = '"Assets/Authentication/Scripts/Broadcast/ImamBroadcastShutdown.cs"'
if partial not in lines:
    lines.append(partial)
lines.append('-out:"Tools/BroadcastShutdown/CompiledCurrentUnity.dll"')
(HERE / "compile_current.rsp").write_text("\n".join(lines), encoding="utf-8")
print("Extracted actual stop entry, exit boundaries and publication teardown methods.")
