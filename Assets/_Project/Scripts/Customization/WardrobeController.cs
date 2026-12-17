using System.Collections.Generic;
using AnimeStudio.Core;
using AnimeStudio.Core.Actors;
using AnimeStudio.Data;
using UnityEngine;

namespace AnimeStudio.Customization
{
    /// <summary>
    /// Spawns and removes equipment (hair, outfit, headwear, accessory) on an
    /// actor so it matches the profile's equippedItemIds. One item per slot.
    /// Rigid parts are parented to bones in actor-aligned axes; skinned parts
    /// are rebound to the actor's skeleton by bone name.
    /// </summary>
    public sealed class WardrobeController
    {
        private const string EquipmentRootName = "Equipment";

        private sealed class EquippedItem
        {
            public EquipmentItemSO item;
            public readonly List<GameObject> partInstances = new List<GameObject>();
            public readonly List<Renderer> renderers = new List<Renderer>();
            public readonly List<Material> ownedMaterials = new List<Material>();
        }

        private readonly Dictionary<EquipmentSlot, EquippedItem> equippedBySlot = new Dictionary<EquipmentSlot, EquippedItem>();
        private readonly Dictionary<string, Transform> skeletonByName = new Dictionary<string, Transform>();
        private readonly List<EquipmentSlot> slotsToClear = new List<EquipmentSlot>();
        private readonly Dictionary<EquipmentSlot, EquipmentItemSO> wantedBySlot = new Dictionary<EquipmentSlot, EquipmentItemSO>();

        private ActorRig actorRig;
        private Transform skinnedEquipmentRoot;

        public void Bind(ActorRig rig)
        {
            UnequipAll();
            actorRig = rig;
            skinnedEquipmentRoot = null;
            skeletonByName.Clear();
            IndexSkeleton(rig.transform);
        }

        /// <summary>
        /// Makes the actor wear exactly the profile's items. Returns true if anything
        /// changed, in which case colours and blendshapes need rebinding.
        /// </summary>
        public bool Synchronize(CharacterProfileData profile, CustomizationCatalogSO catalog, MaterialColorDriver colorDriver)
        {
            if (actorRig == null || catalog == null) return false;

            wantedBySlot.Clear();
            for (int idIndex = 0; idIndex < profile.equippedItemIds.Count; idIndex++)
            {
                EquipmentItemSO item = catalog.FindItem(profile.equippedItemIds[idIndex]);
                if (item == null)
                {
                    Debug.LogWarning("[WardrobeController] Unknown item id '" + profile.equippedItemIds[idIndex] + "' ignored.");
                    continue;
                }
                wantedBySlot[item.Slot] = item; // Last one wins if a profile lists two items for one slot.
            }

            bool changed = false;

            slotsToClear.Clear();
            foreach (KeyValuePair<EquipmentSlot, EquippedItem> equipped in equippedBySlot)
            {
                if (!wantedBySlot.TryGetValue(equipped.Key, out EquipmentItemSO wantedItem) || wantedItem != equipped.Value.item)
                {
                    slotsToClear.Add(equipped.Key);
                }
            }
            foreach (EquipmentSlot slot in slotsToClear)
            {
                colorDriver.UnregisterRenderers(equippedBySlot[slot].renderers);
                DestroyEquipped(equippedBySlot[slot]);
                equippedBySlot.Remove(slot);
                changed = true;
            }

            foreach (KeyValuePair<EquipmentSlot, EquipmentItemSO> wanted in wantedBySlot)
            {
                if (equippedBySlot.ContainsKey(wanted.Key)) continue;
                EquippedItem equippedItem = SpawnItem(wanted.Value);
                equippedBySlot.Add(wanted.Key, equippedItem);
                colorDriver.RegisterEquipmentRenderers(wanted.Value.ColorSlotKey, equippedItem.renderers);
                changed = true;
            }

            if (changed)
            {
                actorRig.RefreshRendererCache();
            }
            return changed;
        }

        public void UnequipAll()
        {
            foreach (EquippedItem equippedItem in equippedBySlot.Values)
            {
                DestroyEquipped(equippedItem);
            }
            equippedBySlot.Clear();
        }

        private EquippedItem SpawnItem(EquipmentItemSO item)
        {
            var equippedItem = new EquippedItem { item = item };
            Material placeholderMaterial = null;

            IReadOnlyList<EquipmentPart> parts = item.Parts;
            for (int partIndex = 0; partIndex < parts.Count; partIndex++)
            {
                EquipmentPart part = parts[partIndex];
                if (part == null) continue;

                GameObject partInstance;
                if (part.partPrefab != null)
                {
                    partInstance = Object.Instantiate(part.partPrefab);
                }
                else if (part.placeholderShape != PlaceholderShape.None)
                {
                    if (placeholderMaterial == null)
                    {
                        placeholderMaterial = RuntimeMaterialFactory.CreateLit(item.DefaultColor, 0.35f);
                        placeholderMaterial.name = item.ItemId + "_Material";
                        equippedItem.ownedMaterials.Add(placeholderMaterial);
                    }
                    partInstance = CreatePlaceholder(part.placeholderShape, placeholderMaterial);
                }
                else
                {
                    continue;
                }

                partInstance.name = item.ItemId + "_Part" + partIndex;
                if (part.attachMode == EquipmentAttachMode.SkinToActorSkeleton)
                {
                    AttachSkinned(partInstance);
                }
                else
                {
                    AttachToBone(partInstance, part);
                }

                equippedItem.partInstances.Add(partInstance);
                equippedItem.renderers.AddRange(partInstance.GetComponentsInChildren<Renderer>(true));
            }

            return equippedItem;
        }

        private void AttachToBone(GameObject partInstance, EquipmentPart part)
        {
            Transform bone = actorRig.GetBone(part.attachBone);
            Quaternion alignment = actorRig.GetRestAlignment(part.attachBone);
            if (bone == null)
            {
                bone = actorRig.transform;
                alignment = Quaternion.identity;
            }

            Transform partTransform = partInstance.transform;
            partTransform.SetParent(bone, false);
            // Bone-space offsets, so the part follows the bone's customized scale
            // (bigger head, bigger hair). Assumes rest bone scale 1, true for VRM and the mannequin.
            partTransform.localPosition = alignment * part.localPosition;
            partTransform.localRotation = alignment * Quaternion.Euler(part.localEulerAngles);
            partTransform.localScale = part.localScale;
        }

        private void AttachSkinned(GameObject partInstance)
        {
            if (skinnedEquipmentRoot == null)
            {
                skinnedEquipmentRoot = new GameObject(EquipmentRootName).transform;
                skinnedEquipmentRoot.SetParent(actorRig.transform, false);
            }
            partInstance.transform.SetParent(skinnedEquipmentRoot, false);

            SkinnedMeshRenderer[] meshRenderers = partInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (SkinnedMeshRenderer meshRenderer in meshRenderers)
            {
                Transform[] sourceBones = meshRenderer.bones;
                var reboundBones = new Transform[sourceBones.Length];
                int missingCount = 0;
                for (int boneIndex = 0; boneIndex < sourceBones.Length; boneIndex++)
                {
                    Transform sourceBone = sourceBones[boneIndex];
                    if (sourceBone != null && skeletonByName.TryGetValue(sourceBone.name, out Transform actorBone))
                    {
                        reboundBones[boneIndex] = actorBone;
                    }
                    else
                    {
                        reboundBones[boneIndex] = sourceBone;
                        missingCount++;
                    }
                }
                meshRenderer.bones = reboundBones;

                if (meshRenderer.rootBone != null &&
                    skeletonByName.TryGetValue(meshRenderer.rootBone.name, out Transform actorRootBone))
                {
                    meshRenderer.rootBone = actorRootBone;
                }

                if (missingCount > 0)
                {
                    Debug.LogWarning("[WardrobeController] " + meshRenderer.name + ": " + missingCount +
                                     " bones not found on the actor skeleton; they keep the item's own bones.");
                }
            }
        }

        private void IndexSkeleton(Transform current)
        {
            // First match wins, so duplicate names deeper in the hierarchy don't override bones.
            if (!skeletonByName.ContainsKey(current.name)) skeletonByName.Add(current.name, current);
            for (int childIndex = 0; childIndex < current.childCount; childIndex++)
            {
                IndexSkeleton(current.GetChild(childIndex));
            }
        }

        private static GameObject CreatePlaceholder(PlaceholderShape shape, Material material)
        {
            PrimitiveType primitiveType;
            switch (shape)
            {
                case PlaceholderShape.Capsule: primitiveType = PrimitiveType.Capsule; break;
                case PlaceholderShape.Cube: primitiveType = PrimitiveType.Cube; break;
                case PlaceholderShape.Cylinder: primitiveType = PrimitiveType.Cylinder; break;
                default: primitiveType = PrimitiveType.Sphere; break;
            }

            GameObject placeholder = GameObject.CreatePrimitive(primitiveType);
            Object.Destroy(placeholder.GetComponent<Collider>());
            placeholder.GetComponent<Renderer>().sharedMaterial = material;
            return placeholder;
        }

        private static void DestroyEquipped(EquippedItem equippedItem)
        {
            foreach (GameObject partInstance in equippedItem.partInstances)
            {
                if (partInstance == null) continue;
                // Detach first: Destroy is deferred to end of frame, and renderer or
                // blendshape scans later this frame must not find the old item.
                partInstance.SetActive(false);
                partInstance.transform.SetParent(null, false);
                Object.Destroy(partInstance);
            }
            foreach (Material ownedMaterial in equippedItem.ownedMaterials)
            {
                if (ownedMaterial != null) Object.Destroy(ownedMaterial);
            }
        }
    }
}
