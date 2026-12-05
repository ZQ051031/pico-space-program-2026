"""Compile project code against official Unity and PICO assemblies without a Unity license."""

import argparse
import os
from pathlib import Path
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[1]


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--unity-data", required=True, type=Path, help="Unity Linux Editor's Editor/Data")
    parser.add_argument("--pico-sdk", required=True, type=Path, help="Pinned PICO Unity SDK checkout")
    parser.add_argument("--input-package", required=True, type=Path, help="Extracted Unity Input System package")
    args = parser.parse_args()

    dotnet = os.environ.get("DOTNET", "dotnet")
    sdk_list = subprocess.check_output([dotnet, "--list-sdks"], text=True).splitlines()
    version, sdk_dir = sdk_list[-1].split(" [", 1)
    compiler = Path(sdk_dir.rstrip("]")) / version / "Roslyn/bincore/csc.dll"
    managed = args.unity_data / "Managed"
    engine = sorted(managed.glob("UnityEngine*.dll")) + sorted((managed / "UnityEngine").glob("Unity*.dll"))
    base = [args.unity_data / "NetStandard/ref/2.1.0/netstandard.dll"]
    netfx = args.unity_data / "NetStandard/compat/2.1.0/shims/netfx"
    core = sorted((ROOT / "Assets/StudyRoom/Core").glob("*.cs"))
    runtime = sorted((ROOT / "Assets/StudyRoom/Runtime").glob("*.cs"))
    editor = sorted((ROOT / "Assets/StudyRoom/Editor").glob("*.cs"))
    ugui_root = args.unity_data / "Resources/PackageManager/BuiltInPackages/com.unity.ugui/Runtime/UGUI"
    input_root = args.input_package / "InputSystem"
    pico = args.pico_sdk / "SpatialAdapter/Scripts"
    unity_symbols = "UNITY_6000_0_OR_NEWER,UNITY_6000_3_OR_NEWER,UNITY_2023_2_OR_NEWER,UNITY_2022_3_OR_NEWER"
    ui_symbols = "PACKAGE_PHYSICS,PACKAGE_PHYSICS2D,PACKAGE_ANIMATION,PACKAGE_UITOOLKIT,PACKAGE_INPUTSYSTEM"
    input_symbols = ("UNITY_INPUT_SYSTEM_ENABLE_UI,UNITY_INPUT_SYSTEM_ENABLE_XR,"
                     "UNITY_INPUT_SYSTEM_ENABLE_PHYSICS,UNITY_INPUT_SYSTEM_ENABLE_PHYSICS2D,"
                     "UNITY_INPUT_SYSTEM_PLATFORM_SCROLL_DELTA,UNITY_INPUT_SYSTEM_INPUT_MODULE_SCROLL_DELTA,"
                     "UNITY_INPUT_SYSTEM_INPUT_MODULE_NAVIGATION_DEVICE_TYPE,"
                     "UNITY_INPUT_SYSTEM_SENDPOINTERHOVERTOPARENT,UNITY_INPUT_SYSTEM_PLATFORM_POLLING_FREQUENCY")

    with tempfile.TemporaryDirectory(prefix="study-room-csc-") as directory:
        work = Path(directory)

        def compile_assembly(name, sources, references, defines="", unsafe=False, dependency=False):
            if not sources:
                raise SystemExit(f"No source files found for {name}")
            output = work / (name + ".dll")
            rsp = work / (name + ".rsp")
            options = ["-nologo", "-nostdlib", "-target:library", f'-out:"{output}"']
            for reference in dict.fromkeys(references):
                if not reference.is_file():
                    raise SystemExit(f"Missing reference assembly: {reference}")
                options.append(f'-r:"{reference.resolve()}"')
            if defines:
                options.append(f"-define:{defines}")
            if unsafe:
                options.append("-unsafe")
            if dependency:
                options.append("-warn:0")
            options.extend(f'"{source.resolve()}"' for source in sources)
            rsp.write_text("\n".join(options) + "\n", encoding="utf-8")
            subprocess.run([dotnet, str(compiler), f"@{rsp}"], check=True)
            print(f"Compiled {name} ({len(sources)} sources)", flush=True)
            return output

        logic = compile_assembly("SpatialStudyRoom.Core", core, base)
        ui = compile_assembly("UnityEngine.UI", sorted(ugui_root.rglob("*.cs")), base + engine,
                              unity_symbols + "," + ui_symbols, dependency=True)
        input_sources = sorted(
            source for source in input_root.rglob("*.cs")
            if not {"Editor", "InputForUI"}.intersection(source.relative_to(input_root).parts))
        inputs = compile_assembly("Unity.InputSystem", input_sources, base + engine + [ui],
                                  unity_symbols + "," + input_symbols, unsafe=True, dependency=True)
        common = base + engine + [ui, inputs, logic]
        name = "ByteDance.PICO.SpatialAdapter.Runtime.dll"
        android = common + [netfx / "mscorlib.dll", netfx / "System.dll", netfx / "System.Core.dll"]
        compile_assembly("StudyRoom.Android", runtime, android + [pico / "Android" / name],
                         unity_symbols + ",UNITY_ANDROID")
        for_editor = common + [pico / "Standalone" / name]
        compiled = compile_assembly("SpatialStudyRoom.Runtime", runtime, for_editor,
                                    unity_symbols + ",UNITY_EDITOR,UNITY_EDITOR_LINUX")
        compile_assembly("SpatialStudyRoom.Editor", editor, for_editor + [compiled],
                         unity_symbols + ",UNITY_EDITOR,UNITY_EDITOR_LINUX")


if __name__ == "__main__":
    main()
