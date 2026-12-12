using UnityEditor;
using UnityEngine;

namespace IslandZero.Editor
{
    /// <summary>
    /// Editor-only utility to register required custom tags and layers in ProjectSettings.
    /// Call IslandZeroTagManager.EnsureTagsAndLayers() before scene generation.
    /// </summary>
    public static class IslandZeroTagManager
    {
        // Required tags used throughout the project
        private static readonly string[] RequiredTags =
        {
            "Interactable",
            "Collectible",
            "Environment",
            "Player"
        };

        // Required layers (if any custom layers needed)
        private static readonly string[] RequiredLayers =
        {
            // No custom layers currently required beyond Default, UI, etc.
        };

        /// <summary>
        /// Ensures all required tags exist in the Tag Manager.
        /// Creates missing tags without removing existing ones.
        /// Returns true if all tags are registered successfully.
        /// </summary>
        public static bool EnsureTagsAndLayers()
        {
            bool allOk = true;
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tagsProp = tagManager.FindProperty("tags");

            foreach (var tag in RequiredTags)
            {
                if (!HasTag(tagsProp, tag))
                {
                    AddTag(tagsProp, tag);
                    Debug.Log($"[IslandZero] Registered missing tag: '{tag}'");
                    allOk = true; // Will save after loop
                }
                else
                {
                    Debug.Log($"[IslandZero] Tag '{tag}' already exists.");
                }
            }

            if (allOk)
            {
                tagManager.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                Debug.Log("[IslandZero] Tag Manager updated successfully.");
            }

            return allOk;
        }

        /// <summary>
        /// Validates that all required tags exist. Does not modify.
        /// </summary>
        public static bool ValidateTags()
        {
            var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tagsProp = tagManager.FindProperty("tags");

            bool allExist = true;
            foreach (var tag in RequiredTags)
            {
                if (!HasTag(tagsProp, tag))
                {
                    Debug.LogError($"[IslandZero] Missing required tag: '{tag}'");
                    allExist = false;
                }
            }
            return allExist;
        }

        private static bool HasTag(SerializedProperty tagsProp, string tag)
        {
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                    return true;
            }
            return false;
        }

        private static void AddTag(SerializedProperty tagsProp, string tag)
        {
            tagsProp.arraySize++;
            tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
        }
    }
}