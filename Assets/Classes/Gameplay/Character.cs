using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Reflection;
using UnityEngine;
using UnityExtens;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

public class Character : MonoBehaviour
{
    public static List<Character> characters = new List<Character>();

    [System.Serializable]
    public class CharacterSerialized
    {
        public Inventory inventory;
        public Stats stats;
        public CharacterDescription description;

        public CharacterSerialized(Character character) => 
            (this.inventory, this.stats, this.description) = (character.inventory, character.stats, character.description);
    }

    [System.Serializable]
    public class ItemsStack 
    {
        [SerializeField]
        int _count;

        public string id;

        public delegate void StackDelegate();

        public event StackDelegate OnCountChanged;

        public int count 
        {
            get => _count;
            set 
            {
                _count = value;
                OnCountChanged?.Invoke();
            }
        }

        public ItemsStack(string id, int count = 1) 
        {
            this.id = id;
            this.count = count;
        }
    }

    public class EquipmentObject
    {
        public AsyncOperationHandle<GameObject> loadHandle;

        GameObject _obj;
        public ShapeKeysDriver shapeKeysDriver;

        public ClothObject clothObject;

        public GameObject obj
        {
            get => _obj;
            set 
            {
                _obj = value;
                shapeKeysDriver = obj.GetComponent<ShapeKeysDriver>();
            }
        }

        public void destroy()
        {
            Destroy(obj);

            if (loadHandle.IsValid())
            {
                Addressables.Release(loadHandle);
            }
        }

        public EquipmentObject(AsyncOperationHandle<GameObject> loadHandle, ClothObject cloth) => (this.loadHandle, this.clothObject) = (loadHandle, cloth);
    }

    [System.Serializable]
    public class Inventory : ISerializationCallbackReceiver
    {
        public List<ItemsStack> items;
        public List<ItemsStack> equipment;
        public List<ItemsStack> hotbar;

        [System.NonSerialized]
        public int selectedToolIndex = -1;

        public delegate void InventoryDelegate(string id, bool status);

        public event InventoryDelegate OnEquipmentUpdated;

        public delegate void ListDelegate(List<ItemsStack> list, string id, int count);

        public event ListDelegate OnItemAdded;

        public delegate void ToolDelegate(int index);

        public event ToolDelegate OnToolEquipped;

        public Dictionary<string, EquipmentObject> equipmentObjects;

        public static readonly Dictionary<Filter, int> listsItemsLimit = new Dictionary<Filter, int>
        {
            {Filter.Items, int.MaxValue },
            {Filter.Equipment, 20 },
            {Filter.Hotbar, 5},
            {Filter.None, int.MaxValue}
        };

        [System.Flags]
        public enum Filter
        {
            None = 0,
            Items = 1,
            Equipment = 2,
            Hotbar = 4,
            All = Items | Equipment | Hotbar,
            Avaiable = Items | Hotbar
        };

        public Filter ListToFilter(List<ItemsStack> list)
        {
            if (list == items)
                return Filter.Items;
            else if (list == equipment)
                return Filter.Equipment;
            else if (list == hotbar)
                return Filter.Hotbar;

            return Filter.None;
        }

        public List<EquipmentObject> GetEquipmentWithType(ClothObject.ClothType type)
        {
            var list = new List<EquipmentObject>();

            foreach (var (str, equipment) in equipmentObjects)
            {
                if (equipment.clothObject.type == type)
                    list.Add(equipment);
            }

            return list;
        }

        public int ItemCount(string id, Filter filter)
        {
            int count = 0;

            if (filter.HasFlag(Filter.Items))
            {
                foreach (ItemsStack stack in items)
                {
                    if (stack.id == id) count += stack.count;
                }
            }
            if (filter.HasFlag(Filter.Equipment))
            {
                foreach (ItemsStack stack in equipment)
                {
                    if (stack.id == id) count += stack.count;
                }
            }
            if (filter.HasFlag(Filter.Hotbar))
            {
                foreach (ItemsStack stack in hotbar)
                {
                    if (stack.id == id) count += stack.count;
                }
            }

            return count;
        }

        public Dictionary<string, int> GetRecipeIngridients(CraftRecipe recipe, Filter filter)
        {
            bool valid = true;

            Dictionary<string, int> ingridients = new Dictionary<string, int>();

            foreach (CraftRecipe.RecipeElement recipeElement in recipe.recipe)
            {
                bool _valid = false;
                foreach (string id in recipeElement.ids)
                {
                    if (ItemCount(id, filter) >= recipeElement.count) 
                    {
                        ingridients[id] = recipeElement.count;
                        _valid = true;
                        break;
                    }
                }
                if (!_valid)
                {
                    valid = false;
                    break;
                }
            }

            if (!valid) return null;

            return ingridients;
        }

        public void Remove(string id, Filter filter, int count = 1)
        {
            var steps = new[]
            {
                (Flag: Filter.Items, List: items),
                (Flag: Filter.Hotbar, List: hotbar),
                (Flag: Filter.Equipment, List: equipment)
            };

            foreach (var step in steps)
            {
                if (count <= 0) break;
                if (!filter.HasFlag(step.Flag)) continue;
                
                int removeCount = Mathf.Min(ItemCount(id, step.Flag), count);

                AddToList(step.List, id, -removeCount);
                count -= removeCount;
            }
        }

        public void AddToList(List<ItemsStack> list, string id, int count = 1) 
        {
            bool hasStack = false;

            for (int i = 0; i < list.Count; i++) 
            {
                ItemsStack stack = list[i];
                if (stack.id == id) 
                {
                    stack.count += count;

                    if (stack.count < 1)
                    {
                        list.RemoveAt(i);
                        if (list == equipment)
                        {
                            OnEquipmentUpdated?.Invoke(id, false);
                        }
                    }

                    hasStack = true;
                    break;
                }
            }

            if (!hasStack)
            {
                list.Add(new ItemsStack(id, count));
                if (list == equipment)
                {
                    OnEquipmentUpdated?.Invoke(id, true);
                }
            }

            OnItemAdded?.Invoke(list, id, count);
        }

        public void AddListToList(List<ItemsStack> list, List<string> ids, bool add = true)
        {
            foreach (string item in ids)
            {
                int count = add ? 1 : -1;
                AddToList(list, item, count);
            }
        }
        
        public void EquipTool(int index)
        {
            OnToolEquipped.Invoke(index);

            if (index < hotbar.Count && index > 0) 
            {
                selectedToolIndex = index;
            }
            else
            {
                selectedToolIndex = -1;
            }
        }

        public virtual void OnAfterDeserialize()
        {
            equipmentObjects = new Dictionary<string, EquipmentObject>();
        }

        public virtual void OnBeforeSerialize()
        {
            
        }
    }

    [System.Serializable]
    public class Stats
    {
        public float health;
        public int level;

        [System.NonSerialized]
        public float speed; 
        [System.NonSerialized]
        public float maxHealth;

        public static StatsConfig config => ResourcesManager.Instance.statsConfig;

        public static float StatProgression(Stat progressionType, int level)
        {
            switch (progressionType)
            {
                case Stat.Health:
                    return config.startHealth + (config.startHealth * 0.1f) * level;
                case Stat.Speed:
                    return config.startSpeed + level * 2;
            }
            return 0;
        }

        public enum Stat 
        {
            Health,
            Speed
        };

        public void Initialize()
        {
            this.maxHealth = Stats.StatProgression(Stat.Health, level);
            this.speed = Stats.StatProgression(Stat.Speed, level);
        }

        public Stats(int startLevel = 0)
        {
            this.level = startLevel;
            this.health = 1;

            Initialize();
        }
    }

    public class BodySliderBones
    {
        public ShapeKeysDriver.MinMaxRange range;
        public ShapeKeysDriver.Mapping mapping;
        public List<BoneTree> boneTrees;

        public List<ClothObject.BodyBoneTreeModifier> modifiers = new();

        public BodySliderBones(List<BoneTree> boneTrees, ShapeKeysDriver.Mapping mapping, ShapeKeysDriver.MinMaxRange range)
        {
            this.boneTrees = boneTrees;
            this.mapping = mapping;
            this.range = range;
        }
    }

    [System.Serializable]
    public class BodySliders : ResourcesManager.SyncDictionary<string, float>
    {
        [System.NonSerialized]
        public ShapeKeysDriver shapeKeysDriver;
        [System.NonSerialized]
        public Dictionary<string, BodySliderBones> boneTrees;
        [System.NonSerialized]
        public Dictionary<string, EquipmentObject> equipmentObjects;
        [System.NonSerialized]
        public CharacterComponents.SliderType slidersType;

        public void ApplyBoneTree(string key, float value)
        {
            if (boneTrees.TryGetValue(key, out BodySliderBones shapeBones))
            {
                float mapped = ShapeKeysDriver.MapValue(value, shapeBones.mapping, shapeBones.range);
                float normalized = shapeBones.range.Normal(mapped);

                foreach (ClothObject.BodyBoneTreeModifier modifier in shapeBones.modifiers)
                    normalized *= modifier.factor;

                foreach (BoneTree boneTree in shapeBones.boneTrees)
                    boneTree.influence = normalized;
            }
        }

        public void SetBoneTreeModifiers(ClothObject.BodyBoneTreeModifier[] modifiers, bool status)
        {
            foreach (ClothObject.BodyBoneTreeModifier modifier in modifiers)
            {
                if (boneTrees.TryGetValue(modifier.boneTree, out BodySliderBones shapeBones))
                {
                    if (status)
                        shapeBones.modifiers.Add(modifier);
                    else
                        shapeBones.modifiers.Remove(modifier);

                    ApplyBoneTree(modifier.boneTree, GetSlider(modifier.boneTree));
                }
            }
        }

        public void ApplyShape(string key) 
        {
            float value = GetSlider(key);

            shapeKeysDriver?.SetKey(key, value);

            if (slidersType == CharacterComponents.SliderType.Body)
            {
                foreach (KeyValuePair<string, EquipmentObject> kvp in equipmentObjects)
                {
                    EquipmentObject equipmentObject = kvp.Value;

                    equipmentObject.shapeKeysDriver?.SetKey(key, value);
                }
            }

            ApplyBoneTree(key, value);
        }

        public float GetSlider(string name) => TryGetValue(name, out float value) ? value : 0f;

        public void SetSlider(string name, float value)
        {
            dictionary[name] = value;
            ApplyShape(name);
        }

        public void ApplyAll()
        {
            foreach (var kvp in dictionary)
            {
                ApplyShape(kvp.Key);
            }
        }

        public override void OnAfterDeserialize()
        {
            base.OnAfterDeserialize(); 

            boneTrees = new Dictionary<string, BodySliderBones>();
        }
    }

    [System.Serializable]
    public class Slots<T>
    {
        public List<T> slots;

        public T this[int slot] 
        {
            get => slots.Count >= slot ? slots[slot-1] : default(T);
            set 
            {
                if (slots.Count < slot)
                {
                    for (int i = slots.Count; i < slot-1; i++)
                        slots.Add(default(T));

                    slots.Add(value);
                    return;
                }
                slots[slot-1] = value;
            }
        }
    }

    [System.Serializable]
    public class Personality
    {
        public bool Nudist;
        public bool Nymphomaniac;
        public bool Myopia;

        public delegate void PersonalityUpdate(string field, bool newStatus, bool lastStatus);

        public event PersonalityUpdate OnPersonalityUpdated;

        public Dictionary<string, bool> GetAllFields()
        {
            var dictionary = new Dictionary<string, bool>();

            FieldInfo[] fields = typeof(Personality).GetFields(BindingFlags.Public | BindingFlags.Instance);

            foreach (FieldInfo field in fields)
            {
                dictionary[field.Name] = (bool)field.GetValue(this);
            }

            return dictionary;
        }

        public bool this[string key]
        {
            get
            {
                FieldInfo fieldInfo = typeof(Personality).GetField(key, BindingFlags.Public | BindingFlags.Instance);

                if (fieldInfo != null)
                    return (bool)fieldInfo.GetValue(this);

                return false;
            }
            set 
            {
                FieldInfo fieldInfo = typeof(Personality).GetField(key, BindingFlags.Public | BindingFlags.Instance);

                if (fieldInfo != null)
                {
                    bool lastStatus = (bool)fieldInfo.GetValue(this);
                    if (lastStatus != value)
                    {
                        fieldInfo.SetValue(this, value);
                        OnPersonalityUpdated?.Invoke(key, value, lastStatus);
                    }
                }
            }
        }
    }

    [System.Serializable]
    public class CharacterDescription
    {
        [System.Serializable]
        public enum Gender
        {
            Male,
            Female
        };

        [System.Serializable]
        public enum Race
        {
            Caucasian = 1,
            Negro = 2,
            Animal = 4
        }

        public Gender gender;
        public Race race;
        public BodySliders bodySliders;
        public BodySliders headSliders;

        public Personality personality;

        public int hairId;

        public Slots<Color> colorSlots;
        public Slots<int> textureSlots;

        public void ApplySliders()
        {
            bodySliders.ApplyAll();
            headSliders.ApplyAll();
        }
    }

    public class CharacterComponents
    {
        public Rigidbody rigidBody;
        public Animator animator;
        public WaterPhysics waterPhysics;
        public Transform headPivot;
        public SkinnedMeshRenderer body, head;
        public Transform rig;
        public Transform cameraPoint;

        public CharacterSounds characterSounds;

        public Transform footPoint;

        public int layer;

        public CharacterComponent hair = new();
        public CharacterComponent penis = new();

        public DynamicTexture bodyTexture;
        public DynamicTexture headTexture;

        [System.Serializable]
        public enum SliderType
        {
            Head,
            Body
        }

        [System.Serializable]
        public class CharacterSlidersBoneTree
        {
            public SliderType type;

            public ShapeKeysDriver.Mapping mapping;
            public ShapeKeysDriver.MinMaxRange range;

            public string sliderName;
            public string tag;
        }

        public struct CharacterSounds
        {
            public Transform transform;

            public AudioSource footsteps;
            public AudioSource water;

            public CharacterSounds(Transform transform)
            {
                this.transform = transform;

                footsteps = transform.Find("Footstep").GetComponent<AudioSource>();
                water = transform.Find("Water").GetComponent<AudioSource>();
            }
        }

        [System.Flags]
        public enum Parts
        {
            None = 0,
            Head = 1,
            Torso = 2,
            All = 4
        };

        public class CharacterComponent
        {
            public SkinnedMeshRenderer mesh;
            public Animator animator;

            public bool exist;

            public AsyncOperationHandle<GameObject> loadHandle;

            public int cache;

            void updateVisible()
            {
                if (exist)
                    mesh.enabled = visible;
            }

            public bool Active
            {
                set => _transform.gameObject.SetActive(value);
            }

            Transform _transform;
            public Transform transform
            {
                get => _transform;
                set 
                {
                    _transform = value;

                    if (_transform != null)
                    {
                        _transform.TryGetComponent<Animator>(out animator);

                        mesh = _transform.RecursiveFindTag("CharacterComponentMainMesh")?.GetComponent<SkinnedMeshRenderer>();
                        if (mesh == null)
                            _transform.TryGetComponent(out mesh);

                        exist = true;
                    }
                }
            }

            bool _visible;
            public bool visible 
            {
                get => _visible;
                set 
                {
                    _visible = value;
                    updateVisible();
                }
            }

            public void destroy()
            {
                if (!exist) return;

                Destroy(transform.gameObject);

                if (loadHandle.IsValid())
                {
                    Addressables.Release(loadHandle);
                    loadHandle = default;
                }

                _transform = null;
                mesh = null;
                animator = null;
                exist = false;
            }
        }

        Material[] initialBodyMaterials;

        Parts invisibleParts;

        public Parts InvisibleParts 
        {
            get => invisibleParts;
            set 
            {
                Parts last = invisibleParts;
                invisibleParts = value;

                if (last != value) UpdateInvisibleParts();
            }
        }

        bool PartsHasFlag(Parts flag) => InvisibleParts.HasFlag(flag) || InvisibleParts.HasFlag(Parts.All);

        static readonly List<(Parts Part, int[] MaterialIndices)> bodyMaterialMaps = new List<(Parts, int[])>
        {
            (Parts.Head, null ),
            (Parts.Torso, new[] { 0 } )
        };

        public void UpdateInvisibleParts()
        {
            Material[] materials = body.materials;
            Material invisibleMaterial = ResourcesManager.Instance.invisibleMaterial;

            bool headVisible = !PartsHasFlag(Parts.Head);

            head.enabled = headVisible;
            hair.visible = headVisible;

            bool torsoVisible = !PartsHasFlag(Parts.Torso);

            penis.visible = torsoVisible;

            if (InvisibleParts.HasFlag(Parts.All))
            {
                body.enabled = false;
                return;
            }
            else
                body.enabled = true;

            foreach (var materialMap in CharacterComponents.bodyMaterialMaps)
            {
                bool hasFlag = PartsHasFlag(materialMap.Part);

                if (materialMap.MaterialIndices != null)
                {
                    foreach (int idx in materialMap.MaterialIndices)
                        materials[idx] = hasFlag ? invisibleMaterial : initialBodyMaterials[idx];
                }
            }

            body.materials = materials;
        }

        public void SetRigidbodyEnabled(bool status = true)
        {
            rigidBody.useGravity = status;

            if (status)
            {
                body.gameObject.layer = LayerMask.NameToLayer("Ghost");
                head.gameObject.layer = LayerMask.NameToLayer("Ghost");
            }
            else
            {
                body.gameObject.layer = layer;
                head.gameObject.layer = layer;
            }
        }

        public void InitTextures(bool isPlayer)
        {
            GlobalConfig globalConfig = ResourcesManager.Instance.globalConfig;

            float textureSizeFactor = isPlayer ? 1 : globalConfig.texturesConfig.NonPlayableCharacterTextureSizeFactor;

            Vector2Int _body = globalConfig.texturesConfig.CharacterBodyTextureSize;
            Vector2Int _head = globalConfig.texturesConfig.CharacterHeadTextureSize;

            _body = new Vector2Int(Mathf.FloorToInt(_body.x * textureSizeFactor), Mathf.FloorToInt(_body.y * textureSizeFactor));
            _head = new Vector2Int(Mathf.FloorToInt(_head.x * textureSizeFactor), Mathf.FloorToInt(_head.y * textureSizeFactor));

            if (bodyTexture == null || _body.x != bodyTexture.width || _body.y != bodyTexture.height)
            {
                if (bodyTexture != null)
                    bodyTexture.destroy();

                bodyTexture = new DynamicTexture(_body);

                body.materials[0].SetTexture("_MainTex", bodyTexture.Result);
            }
            if (headTexture == null || _head.x != headTexture.width || _head.y != headTexture.height)
            {
                if (headTexture != null)
                    headTexture.destroy();

                headTexture = new DynamicTexture(_head);

                head.materials[3].SetTexture("_MainTex", headTexture.Result);
            }
        }

        public void destroy()
        {
            hair?.destroy();
            penis?.destroy();

            bodyTexture?.destroy();
            headTexture?.destroy();
        }

        public CharacterComponents(Transform transform, Character character)
        {
            GlobalConfig globalConfig = ResourcesManager.Instance.globalConfig;

            headPivot = transform.RecursiveFindTag("CharacterHeadPivot");
            rig = transform.RecursiveFindTag("CharacterRig");

            footPoint = transform.RecursiveFind("FootPoint");

            transform.TryGetComponent<Rigidbody>(out rigidBody);
            transform.TryGetComponent<Animator>(out animator);
            transform.TryGetComponent<WaterPhysics>(out waterPhysics);

            body = transform.Find("Body")?.GetComponent<SkinnedMeshRenderer>();
            head = transform.Find("Head")?.GetComponent<SkinnedMeshRenderer>();

            cameraPoint = transform.Find("CameraPoint");

            layer = transform.gameObject.layer;

            CharacterDescription description = character.description;

            description.bodySliders.shapeKeysDriver = body?.GetComponent<ShapeKeysDriver>();
            description.headSliders.shapeKeysDriver = head?.GetComponent<ShapeKeysDriver>();

            description.bodySliders.slidersType = SliderType.Body;
            description.headSliders.slidersType = SliderType.Head;

            description.bodySliders.equipmentObjects = character.inventory.equipmentObjects;

            initialBodyMaterials = (Material[])body.materials.Clone();

            InitTextures(character.isPlayer);

            foreach (CharacterSlidersBoneTree sliderBoneTree in character.sliderBoneTrees)
            {
                List<BoneTree> boneTrees = rig.GetDescendantsTag<BoneTree>(sliderBoneTree.tag);

                BodySliderBones bones = new BodySliderBones(boneTrees, sliderBoneTree.mapping, sliderBoneTree.range);

                if (sliderBoneTree.type == SliderType.Body)
                {
                    description.bodySliders.boneTrees.Add(sliderBoneTree.sliderName, bones);
                }
                else
                {
                    description.headSliders.boneTrees.Add(sliderBoneTree.sliderName, bones);
                }
            }

            characterSounds = new CharacterSounds(Instantiate(ResourcesManager.Instance.characterSounds, transform).transform);

            if (description.gender == CharacterDescription.Gender.Male)
            {
                penis.transform = transform.RecursiveFindTag("Penis");
            }
        }
    }

    [System.Flags]
    public enum State
    {
        None = 0,
        Stand = 1,
        Walk = 2,
        Run = 4,
        Jump = 8,
        Freefall = 16,
        Swim = 32
    }

    public class CharacterState
    {
        State currentState;

        public bool RunRequest;

        float jumpTime;
        bool jumpRequest;

        public bool JumpRequest
        {
            get => jumpRequest;
            set
            {
                if (Time.time - jumpTime > Stats.config.jumpCooldown)
                    jumpRequest = value;
            }
        }

        public void JumpCooldown() => (JumpRequest, jumpTime) = (false, Time.time);

        public bool HasState(State state) => currentState.HasFlag(state);

        public void AddState(State state) => currentState |= state;

        public void RemoveState(State state) => currentState &= ~state;
    }

    public bool _isPlayer;
    public bool isPlayer
    {
        get => _isPlayer;
        set
        {
            characterComponents.InitTextures(value);
            _isPlayer = value;
        }
    }

    public Inventory inventory;
    [HideInInspector]
    public Stats stats;
    public CharacterDescription description;

    CharacterSerialized serialized = null;
    public CharacterSerialized Serialized
    {
        get
        {
            if (serialized == null)
                serialized = new CharacterSerialized(this);

            return serialized;
        }
    }

    public CharacterComponents.CharacterSlidersBoneTree[] sliderBoneTrees; 

    [HideInInspector]
    public CharacterComponents characterComponents;

    public int characterID => characters.IndexOf(this);

    public CharacterState characterState = new();

    public static Character CreateCharacter(CharacterSerialized characterSerialized)
    {
        CharacterDescription.Gender gender = characterSerialized.description.gender;
        CharacterDescription.Race race = characterSerialized.description.race;

        if (ResourcesManager.Instance.CharactersModels.TryGetValue(gender, out var races) && races.TryGetValue(race, out GameObject model))
        {
            GameObject characterModel = Instantiate(model);

            Character character = characterModel.GetComponent<Character>();

            characterSerialized.stats.Initialize();

            character.description = characterSerialized.description;
            character.stats = characterSerialized.stats;
            character.inventory = characterSerialized.inventory;

            character.characterComponents = new CharacterComponents(characterModel.transform, character);

            character.Initialize();

            character.UpdateHairStyle();

            for (int i = 1; i <= character.description.colorSlots.slots.Count; i++)
            {
                character.UpdateColorSlots(i);
            }
            for (int i = 1; i <= character.description.textureSlots.slots.Count; i++)
            {
                character.UpdateTextureSlots(i);
            }

            character.description.ApplySliders();

            return character;
        }

        return null;
    }

    public void UpdateHairStyle()
    {
        if (characterComponents == null) return;

        if (description.hairId == characterComponents.hair.cache && description.hairId > 0) return;

        if (ResourcesManager.Instance.Hairs.TryGetValue(description.gender, out List<HairObject> hairs))
        {
            if (description.hairId > hairs.Count) return;

            characterComponents.hair.destroy();

            characterComponents.hair.cache = description.hairId;

            if (description.hairId > 0)
            {
                HairObject hair = hairs[description.hairId - 1];

                AsyncOperationHandle<GameObject> loadHandle = Addressables.LoadAssetAsync<GameObject>(hair.assetReference);

                characterComponents.hair.loadHandle = loadHandle;

                loadHandle.Completed += opHandle => {
                    if (opHandle.Status == AsyncOperationStatus.Succeeded)
                    {
                        GameObject obj = Instantiate(opHandle.Result, characterComponents.headPivot);

                        characterComponents.hair.transform = obj.transform;

                        UpdateColorSlots(1);
                    }
                };
            }
        }
    }

    // SLOTS SIGNATURE
    // 1-19 main slots
    // 20-99 face
    // 100-199 body

    public void UpdateColorSlots(int slot)
    {
        if (characterComponents == null) return;

        Material skinlow   = characterComponents.body.materials[0];
        Material face      = characterComponents.head.materials[3];
        Material eyelashes = characterComponents.head.materials[4];
        Material brows     = characterComponents.head.materials[5];

        Color color = description.colorSlots[slot];

        switch (slot)
        {
            case 1: // Hair
                if (characterComponents.hair.exist)
                    characterComponents.hair.mesh.materials[0].SetColor("_Color", color);
                break;
            case 2: // Butt
                skinlow.SetColor("_ColR2", color);
                break;
            case 3: // Shoulders
                skinlow.SetColor("_ColG2", color);
                break;
            case 4: // Belly and upper chest
                skinlow.SetColor("_ColB2", color);
                break;
            case 5: // Nipples
                skinlow.SetColor("_ColB1", color.RGB());
                break;
            case 6: // Vagina
                skinlow.SetColor("_ColR1", color.RGB());
                break;
            case 7: // Anal
                skinlow.SetColor("_ColG1", color.RGB());
                break;
            case 8: // Lips
                face.SetColor("_ColR1", color);
                break;
            case 9: // Face redness
                face.SetColor("_ColG1", color);
                break;
            case 10: // Eyelashes
                eyelashes.SetColor("_Color", color);
                break;
            case 11: // Brows
                brows.SetColor("_Color", color);
                break;
            case 12: // Skin
                skinlow.SetColor("_MainColor", color.RGB());
                face.SetColor("_MainColor", color.RGB());
                break;
            case 13: // Nails
                characterComponents.bodyTexture.SetColor(3, color.RGB());
                break;
        }


        if (slot >= 20 && slot < 200)
        {
            int textureSlot = description.textureSlots[slot];
            if (slot < 100)
            {
                characterComponents.headTexture.SetColor(slot, color);
            }
            else
            {
                characterComponents.bodyTexture.SetColor(slot, color);
            }
        }
    }

    public interface IAssetLoadHandle
    {
        string LocationKey { get; set; }
        void Release();
    }

    public class AssetLoadHandle<T> : IAssetLoadHandle
    {
        public AsyncOperationHandle<T> handle = default;
        
        public string locationKey;
        public string LocationKey { get => locationKey; set => locationKey = value; }

        public void Release() 
        {
            if (handle.IsValid()) Addressables.Release(handle);
        }
    }

    Dictionary<int, IAssetLoadHandle> texturesHandles = new();

    void LoadTexture<T>(List<IResourceLocation> list, int textureIdx, int colorSlot, Action<T> loaded, Action failed = null)
    {
        if (!texturesHandles.TryGetValue(colorSlot, out var baseHandle))
        {
            baseHandle = new AssetLoadHandle<T>();
            texturesHandles[colorSlot] = baseHandle;
        }

        AssetLoadHandle<T> textureLoadHandle = (AssetLoadHandle<T>)baseHandle;

        if (textureIdx >= list.Count || textureIdx < 0)
        {
            textureLoadHandle.Release();
            failed?.Invoke();
            return;
        }

        IResourceLocation location = list[textureIdx];

        if (location.PrimaryKey == textureLoadHandle.LocationKey && textureLoadHandle.handle.IsValid())
        {
            if (textureLoadHandle.handle.IsDone && textureLoadHandle.handle.Status == AsyncOperationStatus.Succeeded)
            {
                loaded?.Invoke(textureLoadHandle.handle.Result);
            }
            return;
        }

        textureLoadHandle.Release();

        AsyncOperationHandle<T> handle = Addressables.LoadAssetAsync<T>(location);

        textureLoadHandle.LocationKey = location.PrimaryKey;
        textureLoadHandle.handle = handle;

        handle.Completed += opHandle => {
            if (opHandle.Status == AsyncOperationStatus.Succeeded)
            {
                loaded?.Invoke(opHandle.Result);
            }
        };
    }

    public void UpdateTextureSlots(int slot)
    {
        if (characterComponents == null) return;

        Material leftPupil     = characterComponents.head.materials[1];
        Material rightPupil    = characterComponents.head.materials[2];

        int idx = description.textureSlots[slot];

        switch (slot)
        {
            case 1: // left pupil
                LoadTexture<Texture2D>(ResourcesManager.Instance.pupilsTextures, idx, slot, texture => leftPupil.SetTexture("_MainTex", texture));
                break;
            case 2: // right pupil
                LoadTexture<Texture2D>(ResourcesManager.Instance.pupilsTextures, idx, slot, texture => rightPupil.SetTexture("_MainTex", texture));
                break;
            case 3: // nails
                LoadTexture<CroppedTexture>(ResourcesManager.Instance.nailsTextures, idx, slot, texture => {
                    characterComponents.bodyTexture.SetTexture(texture, description.colorSlots[13], 3);
                });
                break;
        }

        if (slot >= 20 && slot < 100) // makeup
        {
            LoadTexture<CroppedTexture>(ResourcesManager.Instance.faceMakeupTextures, idx-1, slot, texture => {
                characterComponents.headTexture.SetTexture(texture, description.colorSlots[slot], slot);
            }, () => {
                characterComponents.headTexture.RemoveTexture(slot);
            });
        }
        if (slot >= 100 && slot < 200) // body tats
        {
            LoadTexture<CroppedTexture>(ResourcesManager.Instance.bodyTatsTextures, idx-1, slot, texture => {
                characterComponents.bodyTexture.SetTexture(texture, description.colorSlots[slot], slot);
            }, () => {
                characterComponents.bodyTexture.RemoveTexture(slot);
            });
        }
    }

    public class DynamicTexture
    {
        public int width, height;

        public Dictionary<int, CroppedTexture> textures;
        public Dictionary<int, Color> colors;

        public RenderTexture Result;

        public int composeCount = 0;

        struct EntryData
        {
            public int layer;
            public int unused1, unused2, unused3;

            public uint offsetX, offsetY;
            public uint rectWidth, rectHeight;

            public float compressionX, compressionY, compressionZ, compressionW;

            public float r, g, b, a;
        }

        public void Clear()
        {
            textures.Clear();
            colors.Clear();
        }
        public void RemoveTexture(int slot)
        {
            textures[slot] = null;
            Compose();
        }
        public void SetTexture(CroppedTexture texture, Color color, int slot)
        {
            textures[slot] = texture;
            colors[slot] = color;
            Compose();
        }
        public void SetColor(int slot, Color color)
        {
            colors[slot] = color;
            Compose();
        }

        public void Compose()
        {
            ComputeShader compute = ResourcesManager.Instance.UVAtlasComputeShader;

            int kernel = compute.FindKernel("ComposeAtlas");

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = Result;
            GL.Clear(false, true, Color.clear);
            RenderTexture.active = previous;

            int count = 0;

            int maxWidth = 0;
            int maxHeight = 0;

            foreach (var (slot, texture) in textures)
            {
                if (texture != null)
                {
                    maxWidth = Mathf.Max(texture.texture.width, maxWidth);
                    maxHeight = Mathf.Max(texture.texture.height, maxHeight);
                    count++;
                }
            }

            composeCount = count;

            if (count == 0) return;

            Texture2DArray sources = null;
            ComputeBuffer buffer = null;

            try
            {

                sources = new Texture2DArray(maxWidth, maxHeight, count, TextureFormat.RGBA32, false, true)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };

                EntryData[] metadata = new EntryData[count];

                Color[] pixelsBuffer = new Color[maxWidth * maxHeight];

                int i = 0;
                foreach (var (slot, cropped) in textures)
                {
                    if (cropped == null) continue;

                    Color color = colors[slot];

                    int textureSize = cropped.texture.width * cropped.texture.height;

                    System.Array.Clear(pixelsBuffer, 0, pixelsBuffer.Length);

                    System.Array.Copy(cropped.texture.GetPixels(), 0, pixelsBuffer, 0, textureSize);

                    sources.SetPixels(pixelsBuffer, i, 0);

                    float widthCompressed = (float)cropped.texture.width/cropped.nonCompressedSize.x;
                    float heightCompressed = (float)cropped.texture.height/cropped.nonCompressedSize.y;

                    float widthStretch = (float)width/cropped.originalSize.x;
                    float heightStretch = (float)height/cropped.originalSize.y;

                    metadata[i] = new EntryData
                    {
                        layer = i,
                        offsetX = (uint)cropped.offset.x,
                        offsetY = (uint)(cropped.originalSize.y - cropped.offset.y - cropped.nonCompressedSize.y),
                        rectWidth = (uint)cropped.texture.width,
                        rectHeight = (uint)cropped.texture.height,
                        compressionX = widthCompressed,
                        compressionY = heightCompressed,
                        compressionZ = widthStretch,
                        compressionW = heightStretch,
                        r = color.r, 
                        g = color.g,
                        b = color.b,
                        a = color.a
                    };

                    i++;
                }

                sources.Apply(false, true);

                buffer = new ComputeBuffer(count, 64);
                buffer.SetData(metadata);

                compute.SetInt("_EntryCount", count);
                compute.SetInts("_OutputSize", width, height);
                compute.SetInts("_SourcesSize", maxWidth, maxHeight);
                compute.SetBuffer(kernel, "_Entries", buffer);
                compute.SetTexture(kernel, "_Sources", sources);
                compute.SetTexture(kernel, "_Result", Result);

                compute.Dispatch(kernel, width / 8, height / 8, 1);
            }
            finally
            {
                buffer?.Release();

                if (sources != null)
                    Destroy(sources);
            }
        }

        public void destroy()
        {
            if (Result != null)
            {
                Result.Release();
                Destroy(Result);
            }
        }

        public DynamicTexture(Vector2Int size)
        {
            (width, height) = (size.x, size.y);

            textures = new Dictionary<int, CroppedTexture>();
            colors = new Dictionary<int, Color>();

            Result = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
            {
                enableRandomWrite = true,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Result.Create();
        }
    }

    public void AddToInventoryItems(ItemComponent item) 
    {
        inventory.AddToList(inventory.items, item.id, (int)item.count);
    }

    void LinkEquipmentToRig(SkinnedMeshRenderer mesh)
    {
        if (mesh == null) return;

        mesh.bones = characterComponents.body.bones;
        mesh.rootBone = characterComponents.body.rootBone;
    }

    void UpdateHeels()
    {
        List<EquipmentObject> heels = inventory.GetEquipmentWithType(ClothObject.ClothType.Heels);

        float maxHeelHeight = 0;

        heels.ForEach(x => maxHeelHeight = Mathf.Max(maxHeelHeight, x.clothObject.heelsHeight));

        int heelsLayer = characterComponents.animator.GetLayerIndex("Heels");
        if (heelsLayer != -1)
        {
            characterComponents.animator.SetLayerWeight(heelsLayer, maxHeelHeight);
        }
    }

    void UpdateEquipment(string id, bool status) 
    {
        if (ResourcesManager.Instance.ClothObjects.ContainsKey(id)) 
        {
            if (status && !inventory.equipmentObjects.ContainsKey(id))
            {
                ResourcesManager.Instance.ClothObjects.TryGetValue(id, out ClothObject clothObject);

                AsyncOperationHandle<GameObject> loadHandle = clothObject.assetReference.LoadAssetAsync<GameObject>();

                EquipmentObject equipmentObject = new EquipmentObject(loadHandle, clothObject);

                inventory.equipmentObjects.Add(id, equipmentObject);

                loadHandle.Completed += opHandle => {
                    if (opHandle.Status == AsyncOperationStatus.Succeeded)
                    {
                        GameObject obj = Instantiate(opHandle.Result, transform);

                        equipmentObject.obj = obj;

                        LinkEquipmentToRig(obj.GetComponent<SkinnedMeshRenderer>());

                        description.bodySliders.SetBoneTreeModifiers(clothObject.boneTreeModifiers, true);
                        description.bodySliders.ApplyAll();
                    }
                };
            }
            else if (inventory.equipmentObjects.TryGetValue(id, out EquipmentObject equipmentObject) && !status)
            {
                ResourcesManager.Instance.ClothObjects.TryGetValue(id, out ClothObject clothObject);

                description.bodySliders.SetBoneTreeModifiers(clothObject.boneTreeModifiers, false);

                equipmentObject.destroy();

                inventory.equipmentObjects.Remove(id);
            }
        }
    
        UpdateHeels();
    }

    void UpdateBehavior(string field, bool status, bool lastStatus)
    {
        switch (field)
        {
            case "Nymphomaniac":

                break;
            case "Nudist":
                characterComponents?.animator.SetBool("Nudist", status);
                break;
            case "Myopia":

                break;
        }
    }

    public void Teleport(Vector3 position)
    {
        transform.position = position;
    }

    public void ToolEquipped(int index)
    {
        int lastIndex = inventory.selectedToolIndex;
    }

    public void Start()
    {
        characters.Add(this);
        gameObject.name = string.Format("Character#{0,8:X8}", characterID);
    }

    public void Initialize()
    {
        inventory.OnEquipmentUpdated += UpdateEquipment;
        inventory.OnToolEquipped += ToolEquipped;

        description.personality.OnPersonalityUpdated += UpdateBehavior;

        foreach (ItemsStack item in inventory.equipment)
        {
            UpdateEquipment(item.id, true);
        }
        foreach (var (field, value) in description.personality.GetAllFields())
        {
            UpdateBehavior(field, value, false);
        }

        characterComponents.waterPhysics.InWaterChange += (status) => 
        {
            if (status)
                AnimationWaterSplash(1);
            else
                AnimationWaterSplash(2);
        };
    }

    Transform groundTransform;
    ObjectMaterial.Material groundMaterial;

    void CheckGround()
    {
        if (Physics.Raycast(characterComponents.footPoint.transform.position, Vector3.down, out RaycastHit hit, 0.3f, 1))
        {
            if (hit.transform == MapGenerator.currentMap?.terrainObject.transform)
            {
                groundMaterial = ObjectMaterial.Cell2Material[MapGenerator.currentMap.WorldCoords2Cell(hit.point)];
            }
            else if (hit.transform != groundTransform)
            {
                groundMaterial = ObjectMaterial.GetMaterial(hit.transform);
            }

            groundTransform = hit.transform;
        }
        else
        {
            groundTransform = null;
            groundMaterial = ObjectMaterial.Material.Default;
        }
    }

    Vector3 moveDirection;
    Vector3 rotationTarget = Vector3.forward;
    float moveTime;
    float standingTime;

    public Vector3 MoveDirection
    {
        get => moveDirection;
        set
        {
            if (value.magnitude > 0)
                rotationTarget = value;

            moveDirection = value;
        }
    }

    public void Update()
    {
        if (moveDirection.magnitude > 0.01f)
        {
            characterState.AddState(State.Walk);
        }
        else
            characterState.RemoveState(State.Walk);

        if (characterComponents.waterPhysics.inWater)
            characterState.AddState(State.Swim);
        else
            characterState.RemoveState(State.Swim);

        if (characterComponents != null)
        {
            Animator animator = characterComponents.animator;

            animator.SetFloat("Speed", characterComponents.rigidBody.velocity.magnitude);
            animator.SetBool("Swim", characterState.HasState(State.Swim));
            animator.SetBool("Freefall", characterState.HasState(State.Freefall));
            animator.SetInteger("ClothsCount", inventory.equipment.Count);
        }
    }

    Quaternion lookRotation;

    void FixedUpdate()
    {
        lookRotation = Quaternion.RotateTowards(
            transform.rotation, Quaternion.LookRotation(rotationTarget.normalized, Vector3.up), Time.deltaTime * Mathf.Rad2Deg * 10
        );

        Quaternion rotationOffset = transform.rotation * Quaternion.Inverse(lookRotation);

        transform.rotation = lookRotation * rotationOffset;

        if (characterComponents != null)
        {
            if (characterState.JumpRequest && !characterState.HasState(State.Freefall))
            {
                characterState.AddState(State.Jump);

                characterComponents.rigidBody.AddForce(Vector3.up * Stats.config.jumpForce, ForceMode.Impulse);
            }

            CheckGround();

            if (groundTransform == null)
            {
                if (characterState.JumpRequest && characterState.HasState(State.Jump))
                    characterState.JumpCooldown();
                    
                characterState.AddState(State.Freefall);
            }
            else if (characterState.HasState(State.Freefall))
            {
                characterState.RemoveState(State.Freefall);
                characterState.RemoveState(State.Jump);
            }

            float speed = 0;

            if (characterState.HasState(State.Walk))
            {
                moveTime = Mathf.Min(moveTime + Time.fixedDeltaTime, Stats.config.accelerationTime);
                float acceleration = moveTime/Stats.config.accelerationTime;

                standingTime = Stats.config.decelerationTime * (1 - acceleration);

                speed = stats.speed * Stats.config.accelerationCurve.Evaluate(acceleration);

                if (characterState.RunRequest)
                    characterState.AddState(State.Run);
                else
                    characterState.RemoveState(State.Run);

                if (characterState.HasState(State.Run))
                    speed *= 2;
            }
            else
            {
                standingTime = Mathf.Min(standingTime + Time.fixedDeltaTime, Stats.config.decelerationTime);
                float deceleration = standingTime/Stats.config.decelerationTime;

                moveTime = Stats.config.accelerationTime * (1 - deceleration);

                speed = stats.speed * Stats.config.decelerationCurve.Evaluate(deceleration);
            }

            Vector3 moveForce = rotationTarget * speed;

            Vector3 velocity = characterComponents.rigidBody.velocity;
            Vector3 horizontalVelocity = new Vector3(velocity.x, 0, velocity.z);

            characterComponents.rigidBody.AddForce(moveForce - horizontalVelocity, ForceMode.VelocityChange);
        }
    }

    void OnDestroy()
    {
        foreach (var (key, equipment) in inventory.equipmentObjects)
        {
            equipment.destroy();
        }
        
        characterComponents.destroy();
    }

    public static void PlayRandomSound(AudioSource source, ResourcesManager.SoundClips sounds, int soundIdx = -1)
    {
        if (soundIdx == -1)
            soundIdx = UnityEngine.Random.Range(0, sounds.clips.Length-1);

        AudioClip clip = sounds.clips[soundIdx];

        source.pitch = UnityEngine.Random.Range(sounds.minPitch, sounds.maxPitch);
        source.PlayOneShot(clip);
    }

    public void AnimationWaterSplash(int soundIdx)
    {
        if (ResourcesManager.Instance.WaterSplashSounds.clips.Length > soundIdx)
        {
            Character.PlayRandomSound(characterComponents.characterSounds.water, ResourcesManager.Instance.WaterSplashSounds, soundIdx);
        }
    }

    public void AnimationFootstep()
    {
        if (ResourcesManager.Instance.FootstepsAudioClips.TryGetValue(groundMaterial, out ResourcesManager.SoundClips sounds))
        {
            Character.PlayRandomSound(characterComponents.characterSounds.footsteps, sounds);
        }
    }
}
