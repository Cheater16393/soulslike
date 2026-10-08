using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Souls.Tests
{
    /// <summary>
    /// Guards the bug where the visible character walked away from its own collider and camera. Locomotion is
    /// code-driven, so every clip must have its root translation and rotation baked out; if someone reimports
    /// the pack with default settings the mesh drifts again and this test fails first.
    /// </summary>
    public class AnimationImportSettingsTests
    {
        static readonly string[] Sources =
        {
            "Assets/_Project/Art/Animations/Mixamo",
            "Assets/_Project/Art/Characters/SolusKnight"
        };

        [Test]
        public void EveryCombatClip_BakesRootMotionIntoPose()
        {
            int inspected = 0;

            foreach (string folder in Sources)
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (System.IO.Path.GetFileName(path) == "X Bot.fbx") continue;

                    var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                    Assert.That(importer, Is.Not.Null, path);

                    ModelImporterClipAnimation[] clips = importer.clipAnimations;
                    Assert.That(clips.Length, Is.GreaterThan(0), "no clips configured in " + path);

                    foreach (ModelImporterClipAnimation clip in clips)
                    {
                        Assert.That(clip.keepOriginalPositionXZ, Is.True,
                            clip.name + " in " + path + " still drives the mesh horizontally");
                        Assert.That(clip.keepOriginalOrientation, Is.True,
                            clip.name + " in " + path + " still rotates the mesh independently");
                        inspected++;
                    }
                }
            }

            Assert.That(inspected, Is.GreaterThan(60),
                "expected the whole sword pack plus Solus to be configured, found " + inspected);
        }

        [Test]
        public void SolusIsImportedAsHumanoid()
        {
            string path = "Assets/_Project/Art/Characters/SolusKnight/Solus_The_Knight.fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;

            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.animationType, Is.EqualTo(ModelImporterAnimationType.Human),
                "free retargeted clips only work on a Humanoid avatar");
        }
    }
}
