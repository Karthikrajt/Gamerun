#!/usr/bin/env python3
"""Creates missing Unity .meta files under Assets/ (for editing the project without the Unity Editor).

GUIDs are derived from the asset path, so they are stable and scene/asset references stay valid.
Existing .meta files are never modified. Usage: python3 Tools/unity_meta.py
"""
import hashlib
import os
import sys

TAIL = "  userData: \n  assetBundleName: \n  assetBundleVariant: \n"


def guid_for(path):
    return hashlib.md5(("wildrun:" + path.replace(os.sep, "/")).encode()).hexdigest()


def meta_body(path, is_dir):
    g = guid_for(path)
    if is_dir:
        return f"fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n" + TAIL
    if path.endswith(".cs"):
        return (f"fileFormatVersion: 2\nguid: {g}\nMonoImporter:\n  externalObjects: {{}}\n  serializedVersion: 2\n"
                "  defaultReferences: []\n  executionOrder: 0\n  icon: {instanceID: 0}\n" + TAIL)
    if path.endswith(".asmdef"):
        return f"fileFormatVersion: 2\nguid: {g}\nAssemblyDefinitionImporter:\n  externalObjects: {{}}\n" + TAIL
    if path.endswith(".asset"):
        return f"fileFormatVersion: 2\nguid: {g}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 11400000\n" + TAIL
    return f"fileFormatVersion: 2\nguid: {g}\nDefaultImporter:\n  externalObjects: {{}}\n" + TAIL


def main(root="Assets"):
    created = 0
    for dirpath, dirnames, filenames in os.walk(root):
        entries = [(os.path.join(dirpath, d), True) for d in dirnames]
        entries += [(os.path.join(dirpath, f), False) for f in filenames if not f.endswith(".meta")]
        for path, is_dir in entries:
            if not os.path.exists(path + ".meta"):
                with open(path + ".meta", "w") as fh:
                    fh.write(meta_body(path, is_dir))
                print("created", path + ".meta")
                created += 1
    print(f"{created} meta file(s) created")


if __name__ == "__main__":
    main(*sys.argv[1:])
