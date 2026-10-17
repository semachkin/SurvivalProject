using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityExtens;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class Character : MonoBehaviour
{
    public static List<Character> characters = new List<Character>();

    [System.Serializable]
    public class CharacterSerialized
    {
        public Inventory inventory;
        public Stats stats;
        public CharacterDescription description;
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


        public EquipmentObject(AsyncOperationHandle<GameObject> loadHandle) => this.loadHandle = loadHandle;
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
                            OnEquipmentUpdated.Invoke(id, false);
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
                    OnEquipmentUpdated.Invoke(id, true);
                }
            }

            OnItemAdded.Invoke(list, id, count);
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

                foreach (ClothObject.BodyBoneTreeModifier modifier in shapeBones.modifiers)
                    mapped *= modifier.factor;

                foreach (BoneTree boneTree in shapeBones.boneTrees)
                    boneTree.influence = mapped;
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

        public float GetSlider(string name) => dictionary.TryGetValue(name, out float value) ? value : 0f;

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

        [System.Serializable]
        public class HairColor
        {
            [SerializeField]
            List<Color> colors;

            public Color PrimaryColor => colors.Count > 0 ? colors[0] : Color.white;
            public Color SecondaryColor => colors.Count > 1 ? colors[1] : PrimaryColor;
        }

        public Gender gender;
        public Race race;
        public BodySliders bodySliders;
        public BodySliders headSliders;

        public string hairStyle;
        public HairColor hairColor;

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

        public CharacterSounds characterSounds;

        public Transform footPoint;

        public CharacterComponent hair = new();
        public CharacterComponent penis = new();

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

                        mesh = _transform.RecursiveFind<SkinnedMeshRenderer>()?.GetComponent<SkinnedMeshRenderer>();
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
                Destroy(transform);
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

        public CharacterComponents(Transform transform, Character character)
        {
            headPivot = transform.RecursiveFindTag("CharacterHeadPivot");
            rig = transform.RecursiveFindTag("CharacterRig");

            footPoint = transform.RecursiveFind("FootPoint");

            transform.TryGetComponent<Rigidbody>(out rigidBody);
            transform.TryGetComponent<Animator>(out animator);
            transform.TryGetComponent<WaterPhysics>(out waterPhysics);

            body = transform.Find("Body")?.GetComponent<SkinnedMeshRenderer>();
            head = transform.Find("Head")?.GetComponent<SkinnedMeshRenderer>();

            CharacterDescription description = character.description;

            description.bodySliders.shapeKeysDriver = body?.GetComponent<ShapeKeysDriver>();
            description.headSliders.shapeKeysDriver = head?.GetComponent<ShapeKeysDriver>();

            description.bodySliders.slidersType = SliderType.Body;
            description.headSliders.slidersType = SliderType.Head;

            description.bodySliders.equipmentObjects = character.inventory.equipmentObjects;

            initialBodyMaterials = (Material[])body.materials.Clone();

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

    public bool isPlayer;

    public Inventory inventory;
    [HideInInspector]
    public Stats stats;
    public CharacterDescription description;

    public CharacterComponents.CharacterSlidersBoneTree[] sliderBoneTrees; 

    [HideInInspector]
    public CharacterComponents characterComponents;

    public int characterID => characters.IndexOf(this);

    public CharacterState characterState = new();

    public string HairStyle 
    {
        get => description.hairStyle;
        set 
        {
            description.hairStyle = value;
            UpdateHairStyle();
        }
    }

    public CharacterDescription.HairColor hairColor
    {
        get => description.hairColor;
        set
        {
            description.hairColor = value;
            UpdateHairColor();
        }
    }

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

            character.description.ApplySliders();

            return character;
        }

        return null;
    }

    public void UpdateHairStyle()
    {
        if (characterComponents.hair.exist)
            characterComponents.hair.destroy();

        if (ResourcesManager.Instance.Hairs.TryGetValue(description.hairStyle, out GameObject prefab))
        {
            GameObject hair = Instantiate(prefab, characterComponents.headPivot);

            characterComponents.hair.transform = hair.transform;
        }

        UpdateHairColor();
    }

    public void UpdateHairColor()
    {
        CharacterDescription.HairColor color = description.hairColor;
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

    void UpdateEquipment(string id, bool status) 
    {
        if (ResourcesManager.Instance.ClothObjects.ContainsKey(id)) 
        {
            if (status && !inventory.equipmentObjects.ContainsKey(id))
            {
                ResourcesManager.Instance.ClothObjects.TryGetValue(id, out ClothObject clothObject);

                AsyncOperationHandle<GameObject> loadHandle = clothObject.assetReference.LoadAssetAsync<GameObject>();

                EquipmentObject equipmentObject = new EquipmentObject(loadHandle);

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
            else if (inventory.equipmentObjects.TryGetValue(id, out EquipmentObject equipmentObject))
            {
                ResourcesManager.Instance.ClothObjects.TryGetValue(id, out ClothObject clothObject);

                description.bodySliders.SetBoneTreeModifiers(clothObject.boneTreeModifiers, false);

                Destroy(equipmentObject.obj);

                if (equipmentObject.loadHandle.IsValid())
                {
                    Addressables.Release(equipmentObject.loadHandle);
                }

                inventory.equipmentObjects.Remove(id);
            }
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

        foreach (ItemsStack item in inventory.equipment)
        {
            UpdateEquipment(item.id, true);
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
        if (moveDirection.magnitude > 0)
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
        }
    }

    void FixedUpdate()
    {
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation, Quaternion.LookRotation(rotationTarget.normalized, Vector3.up), Time.deltaTime * Mathf.Rad2Deg * 10
        );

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

    public static void PlayRandomSound(AudioSource source, ResourcesManager.SoundClips sounds, int soundIdx = -1)
    {
        if (soundIdx == -1)
            soundIdx = Random.Range(0, sounds.clips.Length-1);

        AudioClip clip = sounds.clips[soundIdx];

        source.pitch = Random.Range(sounds.minPitch, sounds.maxPitch);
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
