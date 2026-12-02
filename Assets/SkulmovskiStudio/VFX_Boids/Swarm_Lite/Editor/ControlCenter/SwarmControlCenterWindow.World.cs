// -----------------------------------------------------------------------------
// SwarmControlCenterWindow.World.cs
//
// Copyright (c) [2026] Skulmovski Studio. All rights reserved.
// [Skulmovski Studio / https://skulmovski.studio/]
//
// Redistribution or resale outside of its original distribution channel is
// not permitted without written permission from Skulmovski Studio.
// -----------------------------------------------------------------------------

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Space;
using SkulmovskiStudio.VFX_Boids.Swarm_Lite.Scripts.Swarm.Zones;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

#if UNITY_6000_4_OR_NEWER
using SwarmObjectId = UnityEngine.EntityId;
#else
using SwarmObjectId = System.Int32;
#endif

namespace SkulmovskiStudio.VFX_Boids.Swarm_Lite.Editor.ControlCenter
{
    public sealed partial class SwarmControlCenterWindow
    {
        private SwarmWorld CurrentWorld => Reference("world") as SwarmWorld;

        private bool CanEditWorld(SwarmWorld world) =>
            CanCreateSceneObjects() &&
            !EditorApplication.isPlayingOrWillChangePlaymode &&
            world && !EditorUtility.IsPersistent(world) &&
            world.gameObject.scene == controller.gameObject.scene;

        private void BuildWorld()
        {
            var connection = Section("Swarm World");

            Field(connection, "world", "World");
            Note(connection, "World holds the obstacles" +
                             " used by this swarm. Changes affect every " +
                             "controller assigned to the same World.");

            var world = CurrentWorld;
#if UNITY_6000_4_OR_NEWER
            var worldId = !world ? default(SwarmObjectId) : world.GetEntityId();
#else
            var worldId = !world ? 0 : world.GetInstanceID();
#endif
            var create = ActionButton(
                connection,
                "Create & Assign World",
                () => WorldUndo("Create Swarm World",
                    () =>
                    {
                        if (!CurrentWorld && !EditorApplication.isPlayingOrWillChangePlaymode)
                            CreateWorld();
                    }),
                true);

            create.style.display = !world ? DisplayStyle.Flex : DisplayStyle.None;
            _refresh.Add(() =>
                create.SetEnabled(CanCreateSceneObjects() && !EditorApplication.isPlayingOrWillChangePlaymode));

            var queued = false;

            _refresh.Add(() =>
            {
                var current = CurrentWorld;

                if (ShouldKeepWorldList(current, worldId, queued))
                    return;

                queued = true;
                _content.schedule.Execute(() =>
                {
                    if (controller != null && activeTab == 4)
                        BuildContent();
                });
            });

            if (!world)
            {
                Note(connection, "Assign an existing World or create one" +
                                 " above to start adding obstacles.");
                return;
            }

            var warning = Text(
                connection,
                "",
                "swarm-ui-settings-note",
                "swarm-note",
                "swarm-warning");

            _refresh.Add(() => warning.text = EditorApplication.isPlayingOrWillChangePlaymode
                ? "Exit Play Mode to create or connect World objects."
                : !CanEditWorld(world)
                    ? "Use a World in the controller's scene to create or connect objects here."
                    : !world.isActiveAndEnabled
                        ? "This World is disabled. Enable it for its obstacles to affect the swarm."
                        : "");

            BuildWorldObstacles(world);
        }

        private static void WorldUndo(string title, Action action)
        {
            Undo.IncrementCurrentGroup();

            var group = Undo.GetCurrentGroup();

            Undo.SetCurrentGroupName(title);

            try
            {
                action();
            }
            finally
            {
                Undo.CollapseUndoOperations(group);
            }
        }

        private bool CanAttachWorldObstacle(SwarmWorld world)
        {
            var selected = Selection.activeGameObject;

            return CanEditWorld(world) && selected && !EditorUtility.IsPersistent(selected) &&
                   selected.scene == world.gameObject.scene;
        }

        private GameObject CreateWorldObject(SwarmWorld world, string name)
        {
            var go = new GameObject(name);

            Undo.RegisterCreatedObjectUndo(go, "Create " + name);
            SceneManager.MoveGameObjectToScene(go, world.gameObject.scene);
            Undo.SetTransformParent(go.transform, world.transform, "Parent " + name);

            go.transform.position = controller.transform.position;
            return go;
        }

        private void CreateWorldObstacle(SwarmWorld world, SwarmObstacleShape shape)
        {
            if (!CanEditWorld(world))
                return;

            WorldUndo("Create Swarm Obstacle", () =>
            {
                var go = CreateWorldObject(world, "SW_Obstacle_" + shape);
                var obstacle = Undo.AddComponent<SwarmObstacleZone>(go);

                using (var data = new SerializedObject(obstacle))
                {
                    data.FindProperty("useAttachedCollider").boolValue = false;
                    data.FindProperty("shape").enumValueIndex = (int)shape;
                    data.ApplyModifiedProperties();
                }

                ConnectWorldObject(world, obstacle);
                Selection.activeGameObject = go;
                EditorGUIUtility.PingObject(go);
            });
        }

        private void AddSelectedWorldObstacle(SwarmWorld world)
        {
            if (!CanAttachWorldObstacle(world))
                return;

            var selected = Selection.activeGameObject;

            WorldUndo("Connect Selected Swarm Obstacle", () =>
            {
                var obstacle = selected.GetComponent<SwarmObstacleZone>();

                if (obstacle == null)
                    obstacle = Undo.AddComponent<SwarmObstacleZone>(selected);

                ConnectWorldObject(world, obstacle);
                EditorGUIUtility.PingObject(obstacle);
            });
        }

        private static void ConnectWorldObject(SwarmWorld world, Component item)
        {
            if (world == null || item == null)
                return;

            Undo.RecordObject(world, "Connect World Object");

            if (item is SwarmObstacleZone obstacle)
            {
                world.AddObstacle(obstacle);
            }

            EditorUtility.SetDirty(world);

            if (PrefabUtility.IsPartOfPrefabInstance(world))
                PrefabUtility.RecordPrefabInstancePropertyModifications(world);

            EditorSceneManager.MarkSceneDirty(world.gameObject.scene);
        }

        private void BuildWorldReferences(VisualElement parent, SwarmWorld world, string propertyName,
            Type componentType)
        {
            var box = Element(parent, "swarm-reference-list");
            var heading = Element(box, "swarm-list-heading");
            var count = Text(heading, "", "swarm-card-title");
            var rows = Element(box, "swarm-list-rows");
            var footer = Element(box, "swarm-list-footer");

            Text(footer, "Connect Existing", "swarm-card-title").style.alignSelf = Align.Center;

            var picker = new ObjectField
            {
                objectType = componentType,
                allowSceneObjects = true
            };

            picker.AddToClassList("swarm-input");
            footer.Add(picker);

            Note(parent, "Use the field above to connect an existing component." +
                         " Select opens its settings in the Inspector. Remove " +
                         "disconnects it from this World and keeps the scene " +
                         "object. Disabled components do not affect the swarm.");

            var snapshot = new List<Component>();
            var rendered = false;

            picker.RegisterValueChangedCallback(evt =>
            {
                var item = evt.newValue as Component;

                picker.SetValueWithoutNotify(null);

                if (CannotConnectWorldItem(world, item))
                    return;

                ConnectWorldObject(world, item);
                Render();
            });

            Render();

            _refresh.Add(() =>
            {
                picker.SetEnabled(CanEditWorld(world));
                Render();
            });

            return;

            void Render()
            {
                if (!world)
                    return;

                using var data = new SerializedObject(world);
                var array = data.FindProperty(propertyName);
                var changed = !rendered || array.arraySize != snapshot.Count;

                if (!changed)
                    for (var i = 0; i < snapshot.Count; i++)
                        if (array.GetArrayElementAtIndex(i).objectReferenceValue != snapshot[i])
                        {
                            changed = true;
                            break;
                        }

                if (!changed)
                    return;

                rendered = true;

                snapshot.Clear();
                rows.Clear();

                count.text = "Connected " + propertyName + " · " + array.arraySize;

                if (array.arraySize == 0)
                    Note(rows, "None connected. Create one above or assign an existing component below.");

                for (var i = 0; i < array.arraySize; i++)
                {
                    BuildWorldReferenceRow(array, i);
                }
            }

            void BuildWorldReferenceRow(SerializedProperty array, int i)
            {
                var index = i;
                var item = array.GetArrayElementAtIndex(i).objectReferenceValue as Component;

                snapshot.Add(item);
                var row = Element(rows, "swarm-reference-row");
                var field = new ObjectField
                {
                    objectType = componentType,
                    allowSceneObjects = true,
                    value = item
                };

                field.AddToClassList("swarm-input");
                row.Add(field);
                field.RegisterValueChangedCallback(ReplaceReference);
                var select = ActionButton(row, "Select", SelectWorldItem);

                select.SetEnabled(item);
                var remove = ActionButton(row, "×", RemoveWorldReference);

                remove.AddToClassList("swarm-list-icon-button");
                remove.SetEnabled(CanEditWorld(world));

                void ReplaceReference(ChangeEvent<Object> evt)
                {
                    var replacement = evt.newValue as Component;

                    if (IsInvalidWorldReplacement(world, replacement, snapshot))
                    {
                        field.SetValueWithoutNotify(item);
                        return;
                    }

                    using (var current = new SerializedObject(world))
                    {
                        var list = current.FindProperty(propertyName);

                        if (index >= list.arraySize)
                            return;

                        list.GetArrayElementAtIndex(index).objectReferenceValue = replacement;
                        current.ApplyModifiedProperties();
                    }

                    rendered = false;
                    Render();
                }

                void SelectWorldItem()
                {
                    if (!item)
                        return;

                    Selection.activeGameObject = item.gameObject;
                    EditorGUIUtility.PingObject(item);
                }

                void RemoveWorldReference()
                {
                    if (!CanEditWorld(world))
                        return;

                    using (var current = new SerializedObject(world))
                    {
                        var list = current.FindProperty(propertyName);

                        if (index >= list.arraySize)
                            return;

                        list.GetArrayElementAtIndex(index).objectReferenceValue = null;
                        list.DeleteArrayElementAtIndex(index);
                        current.ApplyModifiedProperties();
                    }

                    rendered = false;
                    Render();
                }
            }
        }

        private bool IsInvalidWorldReplacement(SwarmWorld world, Component replacement, List<Component> snapshot) =>
            !CanEditWorld(world) || !replacement || EditorUtility.IsPersistent(replacement) ||
            replacement.gameObject.scene != world.gameObject.scene || snapshot.Contains(replacement);

        private bool CannotConnectWorldItem(SwarmWorld world, Component item) =>
            !CanEditWorld(world) || !item || EditorUtility.IsPersistent(item) ||
            item.gameObject.scene != world.gameObject.scene;

        private bool ShouldKeepWorldList(SwarmWorld current, SwarmObjectId worldId, bool queued) =>
#if UNITY_6000_4_OR_NEWER
            (!current ? default(SwarmObjectId) : current.GetEntityId()) == worldId || queued;
#else
            (!current ? 0 : current.GetInstanceID()) == worldId || queued;
#endif

        private void BuildWorldObstacles(SwarmWorld world)
        {
            var obstacles = Section("Obstacles");

            Note(
                obstacles,
                "Simple shapes that boids steer around. A visual" +
                " mesh or MeshCollider is not used as obstacle geometry."
            );
            var shapes = ActionRow(obstacles, "Create Obstacle");

            EnumActions<SwarmObstacleShape>(shapes, shape => CreateWorldObstacle(world, shape),
                () => CanEditWorld(world));

            var attach = ActionButton(obstacles, "Add Obstacle to Selected Object",
                () => AddSelectedWorldObstacle(world));

            _refresh.Add(() => attach.SetEnabled(CanAttachWorldObstacle(world)));
            Note(
                obstacles,
                "Select a scene object, then use the button above." +
                " Its Box, Sphere or Capsule Collider is picked up when" +
                " adding the component. Without one, turn off Use " +
                "Attached Collider and adjust the manual shape " +
                "in the Inspector. Existing obstacles keep their settings."
            );
            BuildWorldReferences(obstacles, world, "obstacles", typeof(SwarmObstacleZone));
        }
    }
}
#endif
