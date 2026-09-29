using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.Localization;
using UnityEngine.Localization.Tables;

#nullable enable annotations

public class GameInterface : MonoBehaviour
{
    public static GameInterface curInterface;

    public static GlobalConfig.Controls controls;

    public AudioSource buttonClickSound;

    public VisualTreeAsset labelWithMark, craftListElement;

    UIDocument document;

    PanelSettings panelSettings;

    VisualElement inventoryFrame, craftMenu;
    SearchTextField searchBar;

    ListView itemsList, equipmentList, toolsList, hotbarList;
    ListView recipesList, craftsList;

    public LocalizedStrings localizedStrings;

    Character.Inventory currentInventory;

    public HoverBuffer hoverBuffer;
    public Tooltip activeTooltip;

    public delegate void HierarchyUpdated();

    public event HierarchyUpdated onHierarchyUpdated;

    public class Menu
    {
        public static Menu[] Objects;

        public static bool Visible 
        {
            get 
            {
                bool status = false;
                foreach (Menu obj in Menu.Objects)
                {
                    if (obj.visible)
                    {
                        status = true;
                        break;
                    }
                }
                return status;
            }
        }

        public VisualElement element;

        Action? onOpen;
        Action? onClose;

        public bool visible => element.style.display == DisplayStyle.Flex;

        public void Show() {
            bool _visible = this.visible;

            element.style.display = DisplayStyle.Flex;

            if (!_visible && onOpen != null) onOpen();
        }
        public void Hide() {
            if (this.visible && onClose != null) onClose();

            element.style.display = DisplayStyle.None;
        }

        public static Menu GetMenu(VisualElement element)
        {
            foreach (Menu menu in Menu.Objects)
            {
                if (menu.element == element)
                    return menu;
            }
            return null;
        }
    
        public static void VisibleMenu(VisualElement element) 
        {
            Menu menu = GetMenu(element);
            if (menu == null) return;

            foreach(Menu x in Menu.Objects) 
            {
                if (x.visible) x.Hide();
                else if (x == menu) x.Show();
            }
            GameInterface.curInterface.onHierarchyUpdated.Invoke();
        }

        public Menu(VisualElement element, Action? onClose = null, Action? onOpen = null)
        {
            this.element = element;
            this.onOpen = onOpen;
            this.onClose = onClose;
        }
    }

    public class LocalizedStrings
    {
        Dictionary<string, Dictionary<string, LocalizedString>> localisations;

        public LocalizedString GetLocalisation(string group, string id)
        {
            if (!localisations.ContainsKey(group))
            {
                localisations[group] = new Dictionary<string, LocalizedString>();
            }
            Dictionary<string, LocalizedString> dict = localisations[group];

            if (!dict.ContainsKey(id))
            {
                dict[id] = new LocalizedString(group, id);
            }
            return dict[id];
        }

        public LocalizedString GetItemLocalisation(string itemId) => GetLocalisation("Items", itemId);

        public static LocalizedString.ChangeHandler ConnectLocalization(LocalizedString localized, LocalizedString.ChangeHandler handler)
        {
            localized.StringChanged += handler;
            handler(localized.GetLocalizedString());

            return handler;
        }

        public LocalizedStrings()
        {
            this.localisations = new Dictionary<string, Dictionary<string, LocalizedString>>();
        }
    }

    public class HoverBuffer 
    {
        public Character.ItemsStack stack;
        public bool active;
        public Label label;
        public Label tempStackLabel;
        public string labelText;

        public List<Character.ItemsStack> list;
        public ListView listView;

        public List<Character.ItemsStack> usedList;
        public ListView? selectedListView;

        public Character.ItemsStack tempStack;

        public HoverBuffer() 
        {
            tempStack = new Character.ItemsStack(string.Empty);
            labelText = string.Empty;
            active = false;
        }
    }
    
    public class Tooltip
    {
        public string localizedId;
        public string text;

        public bool active;

        static string FindAncestorsTooltip(VisualElement element, int count = 10)
        {
            VisualElement current = element;

            while (current != null && count > 0)
            {
                if (!string.IsNullOrEmpty(current.tooltip))
                    return current.tooltip;
                
                current = current.parent;
                count--;
            }

            return null;
        }

        public void OnPointerOver(PointerOverEvent evt)
        {
            if (evt.target is VisualElement targetElement && FindAncestorsTooltip(targetElement) is string tooltip && !string.IsNullOrEmpty(tooltip))
            {
                Set(tooltip);
            }
            else
            {
                Remove(localizedId);
            }
        }

        public void Set(string id)
        {
            LocalizedString localized = GameInterface.curInterface.localizedStrings.GetLocalisation("Tooltips", id);

            localizedId = id;
            text = localized.GetLocalizedString();

            active = true;
        }
        public void Remove(string id)
        {
            if (localizedId == id)
            {
                active = false;
            }
        }
    }

    class SearchTextField
    {
        public TextField field;

        public delegate void TextDelegate(string newValue);

        public event TextDelegate OnTextChanged;

        EventCallback<ChangeEvent<string>> changeEvent;

        public void SetLabelText(string text)
        {
            field.UnregisterCallback<ChangeEvent<string>>(changeEvent);

            field.label = text;

            field.RegisterCallback<ChangeEvent<string>>(changeEvent);
        }

        public SearchTextField(TextField field) 
        {
            this.field = field;

            changeEvent = evt => OnTextChanged.Invoke(evt.newValue);

            field.RegisterCallback<ChangeEvent<string>>(changeEvent);
        }
    }

    class listElementUserData 
    {
        public LocalizedString localized;
        public LocalizedString.ChangeHandler handler;
        public SearchTextField.TextDelegate? searchHandler;
        public Character.Inventory.ToolDelegate? equippedChanged;
        public Character.Inventory.ListDelegate? itemAdded;
        public Character.Inventory? connectedInventory;
    }
    class listElementUserDataEvents<TEvents> : listElementUserData
    {
        public TEvents evt;
    }

    void ButtonClick(ClickEvent evt) 
    {
        buttonClickSound.Play();
    }

    void inventoryItemAdded(List<Character.ItemsStack> list, string id, int count) 
    {
        if (list == currentInventory.items)
        {
            itemsList.RefreshItems();
        }
        else if (list == currentInventory.equipment)
        {
            equipmentList.RefreshItems();
        }
        else if (list == currentInventory.hotbar)
        {
            toolsList.RefreshItems();
            hotbarList.RefreshItems();
        }
    }

    public void ConnectInventory(Character.Inventory inventory) 
    {
        if (currentInventory is not null)
        {
            currentInventory.OnItemAdded -= inventoryItemAdded;
        }
        currentInventory = inventory;

        inventory.OnItemAdded += inventoryItemAdded;

        itemsList.itemsSource = inventory.items;
        equipmentList.itemsSource = inventory.equipment;
        toolsList.itemsSource = inventory.hotbar;

        hotbarList.itemsSource = inventory.hotbar;
    }

    void InitializeInventoryList(ListView list, string headerLocalizedId) 
    {
        LocalizedStrings.ConnectLocalization(localizedStrings.GetLocalisation("UI", headerLocalizedId), (value) => {
            list.headerTitle = value;
        });

        list.makeItem = () => new Label();

        list.bindItem = (element, index) => {
            Label label = element as Label;
            List<Character.ItemsStack> itemsSource = list.itemsSource as List<Character.ItemsStack>;
            Character.ItemsStack item = itemsSource[index];

            LocalizedString _localized = localizedStrings.GetItemLocalisation(item.id);
            LocalizedString.ChangeHandler _stringChanged = LocalizedStrings.ConnectLocalization(_localized, (value) => {
                label.text = $"{index+1}. {value} ({item.count})";
            });

            SearchTextField.TextDelegate _filterChanged = (filter) => {
                StyleEnum<DisplayStyle> displayStyle = label.text.Contains(filter) ? DisplayStyle.Flex : DisplayStyle.None;
                label.style.display = displayStyle;
            };

            item.OnCountChanged += () => _stringChanged(_localized.GetLocalizedString());

            searchBar.OnTextChanged += _filterChanged;

            EventCallback<MouseEnterEvent> mouseEnterEvt = evt => {
                hoverBuffer.label = label;
                hoverBuffer.active = true;
                hoverBuffer.stack = item;

                hoverBuffer.list = itemsSource;
                hoverBuffer.listView = list;
            };
            EventCallback<MouseLeaveEvent> mouseLeaveEvt = evt => {
                if (hoverBuffer.label == label) {
                    hoverBuffer.active = false;
                }
            };

            label.RegisterCallback<MouseEnterEvent>(mouseEnterEvt);
            label.RegisterCallback<MouseLeaveEvent>(mouseLeaveEvt);

            element.userData = new listElementUserDataEvents<(EventCallback<MouseEnterEvent>, EventCallback<MouseLeaveEvent>)> {
                localized = _localized,
                handler = _stringChanged,
                searchHandler = _filterChanged,
                evt = (mouseEnterEvt, mouseLeaveEvt)
            };
        };
        list.unbindItem = (element, index) => {
            var userData = element.userData as listElementUserDataEvents<(EventCallback<MouseEnterEvent>, EventCallback<MouseLeaveEvent>)>;

            userData.localized.StringChanged -= userData.handler;
            searchBar.OnTextChanged -= userData.searchHandler;

            element.UnregisterCallback<MouseEnterEvent>(userData.evt.Item1);
            element.UnregisterCallback<MouseLeaveEvent>(userData.evt.Item2);

            onHierarchyUpdated?.Invoke();
        };

        list.RegisterCallback<MouseEnterEvent>((MouseEnterEvent evt) => {
            hoverBuffer.selectedListView = list;
        });
        list.RegisterCallback<MouseLeaveEvent>((MouseLeaveEvent evt) => {
            if (hoverBuffer.selectedListView == list) {
                hoverBuffer.selectedListView = null;
            }
        });
    }

    void InitializeInventory() 
    {
        LocalizedStrings.ConnectLocalization(localizedStrings.GetLocalisation("UI", "search"), (value) => {
            searchBar.SetLabelText(value);
        });

        InitializeInventoryList(equipmentList, "equipment");
        InitializeInventoryList(itemsList, "storage");
        InitializeInventoryList(toolsList, "hotbar");
    }

    void InitializeHotbarList()
    {
        hotbarList.makeItem = () => {
            VisualElement template = labelWithMark.Instantiate();

            template.Query().ForEach(child => child.pickingMode = PickingMode.Ignore);

            return template.Q("root");
        };

        hotbarList.bindItem = (element, index) => {
            Label label = element.Q("selectedLabel") as Label;
            VisualElement mark = element.Q("mark") as VisualElement;

            List<Character.ItemsStack> itemsSource = hotbarList.itemsSource as List<Character.ItemsStack>;
            Character.ItemsStack item = itemsSource[index];

            LocalizedString _localized = localizedStrings.GetItemLocalisation(item.id);
            LocalizedString.ChangeHandler _stringChanged = LocalizedStrings.ConnectLocalization(_localized, (value) => {
                label.text = $"{index+1}. {value} ({item.count})";
            });

            Character.Inventory.ToolDelegate _equippedChanged = (newindex) => {
                if (index == newindex)
                    mark.style.display = DisplayStyle.Flex;
                else
                    mark.style.display = DisplayStyle.None;
            };

            item.OnCountChanged += () => _stringChanged(_localized.GetLocalizedString());

            currentInventory.OnToolEquipped += _equippedChanged;

            _equippedChanged(currentInventory.selectedToolIndex);

            element.userData = new listElementUserData {
                localized = _localized,
                handler = _stringChanged,
                equippedChanged = _equippedChanged,
                connectedInventory = currentInventory
            };
        };
        hotbarList.unbindItem = (element, index) => {
            listElementUserData userData = element.userData as listElementUserData;

            userData.localized.StringChanged -= userData.handler;
            userData.connectedInventory.OnToolEquipped -= userData.equippedChanged;
        };
    }

    void InitializeCraftMenu()
    {
        Action<VisualElement,int> unbind = (element, index) => {
            listElementUserData userData = element.userData as listElementUserData;

            userData.localized.StringChanged -= userData.handler;

            onHierarchyUpdated?.Invoke();
        };

        LocalizedStrings.ConnectLocalization(localizedStrings.GetLocalisation("UI", "recipes"), (value) => {
            recipesList.headerTitle = value;
        });

        recipesList.makeItem = () => new Label();

        craftsList.makeItem = () => {
            VisualElement template = craftListElement.Instantiate();

            return template.Q("root");
        };

        recipesList.bindItem = (element, index) => {
            Label label = element as Label;
            List<CraftRecipe> itemsSource = recipesList.itemsSource as List<CraftRecipe>;
            CraftRecipe recipe = itemsSource[index];

            LocalizedString _localized = localizedStrings.GetItemLocalisation(recipe.id);
            LocalizedString.ChangeHandler _stringChanged = LocalizedStrings.ConnectLocalization(_localized, (value) => {
                if (recipe.count > 1)
                    label.text = $"{index+1}. {value} ({recipe.count})";
                else
                    label.text = $"{index+1}. {value}";
            });

            element.userData = new listElementUserData {
                localized = _localized,
                handler = _stringChanged            
            };
        };
        
        craftsList.bindItem = (element, index) => {
            Label itemText = element.Q("result") as Label;
            ListView recipeList = element.Q("recipe") as ListView;

            List<CraftRecipe> itemsSource = craftsList.itemsSource as List<CraftRecipe>;
            CraftRecipe recipe = itemsSource[index];

            LocalizedString _localized = localizedStrings.GetItemLocalisation(recipe.id);
            LocalizedString.ChangeHandler _stringChanged = LocalizedStrings.ConnectLocalization(_localized, (value) => {
                itemText.text = $"{value} ({recipe.count})";
            });

            EventCallback<PointerDownEvent> doubleClickEvt = evt => {
                if (evt.button == 0 && evt.clickCount == 2)
                {
                    Dictionary<string, int> ingridients = currentInventory.GetRecipeIngridients(recipe, Character.Inventory.Filter.Avaiable);

                    if (ingridients == null) return;

                    foreach (var (id, count) in ingridients)
                        currentInventory.Remove(id, Character.Inventory.Filter.Avaiable, count);

                    currentInventory.AddToList(currentInventory.items, recipe.id, recipe.count);

                    evt.StopPropagation(); 
                }
            };

            element.RegisterCallback<PointerDownEvent>(doubleClickEvt);

            recipeList.itemsSource = recipe.recipe.ToList();

            recipeList.makeItem = () => {
                Label label = new Label();

                label.pickingMode = PickingMode.Ignore;

                return label;
            };

            recipeList.bindItem = (_element, index) => {
                Label label = _element as Label;
                CraftRecipe.RecipeElement recipeElement = recipe.recipe[index];

                LocalizedString __localized = localizedStrings.GetItemLocalisation(recipeElement.ids[0]);
                LocalizedString.ChangeHandler __stringChanged = LocalizedStrings.ConnectLocalization(__localized, (value) => {
                    string text = $"{value} ({currentInventory.ItemCount(recipeElement.ids[0], Character.Inventory.Filter.Avaiable)}/{recipeElement.count})";

                    for (int i = 1; i < recipeElement.ids.Length; i++)
                    {
                        string itemId = recipeElement.ids[i];
                        int itemCount = currentInventory.ItemCount(itemId, Character.Inventory.Filter.Avaiable);
                        text += $" || {localizedStrings.GetItemLocalisation(itemId)} ({itemCount}/{recipeElement.count})";
                    }

                    label.text = text;
                });

                _element.userData = new listElementUserData {
                    localized = __localized,
                    handler = __stringChanged            
                };
            };

            recipeList.unbindItem = unbind;

            Character.Inventory.ListDelegate _itemAdded = (list, id, count) => recipeList.RefreshItems();

            currentInventory.OnItemAdded += _itemAdded;

            element.userData = new listElementUserDataEvents<EventCallback<PointerDownEvent>> {
                localized = _localized,
                handler = _stringChanged,
                connectedInventory = currentInventory,
                itemAdded = _itemAdded,
                evt = doubleClickEvt
            };
        };

        craftsList.unbindItem = (element, index) => {
            var userData = element.userData as listElementUserDataEvents<EventCallback<PointerDownEvent>>;

            element.UnregisterCallback<PointerDownEvent>(userData.evt);

            userData.connectedInventory.OnItemAdded -= userData.itemAdded;

            unbind(element, index);
        };

        recipesList.selectedIndicesChanged += selectedIndices => {
            craftsList.itemsSource.Clear();

            foreach (int idx in selectedIndices) 
            {
                CraftRecipe recipe = (recipesList.itemsSource as List<CraftRecipe>)[idx];
                craftsList.itemsSource.Add(recipe);
            }

            craftsList.RefreshItems();
        };

        recipesList.unbindItem = unbind;

        craftsList.itemsSource = new List<CraftRecipe>();
    }

    void InitializeLocalizedStrings(UIDocument document)
    {
        string emptyListStringCache = string.Empty;

        HierarchyUpdated hierarchyCheck = () => {
            List<Label> emptyListLabels = document.rootVisualElement.Query<Label>(className: "unity-list-view__empty-label").ToList();

            foreach (Label label in emptyListLabels)
                label.text = emptyListStringCache;
        };

        LocalizedString.ChangeHandler emptyListChanged = (value) => {
            emptyListStringCache = value;
            
            hierarchyCheck();
        };

        onHierarchyUpdated += hierarchyCheck;

        LocalizedString empty_list = localizedStrings.GetLocalisation("UI", "empty_list");

        empty_list.StringChanged += emptyListChanged;
        emptyListChanged(empty_list.GetLocalizedString());
    }

    void SetCraftMenuList(CraftRecipe.CraftType crafts)
    {
        recipesList.itemsSource = ResourcesManager.Instance.CraftRecipes[crafts];

        craftsList.itemsSource.Clear();

        recipesList.RefreshItems();
        craftsList.RefreshItems();
    }

    void InitializeDocument() 
    {
        document = GetComponent<UIDocument>();

        panelSettings = document.panelSettings;

        hoverBuffer = new HoverBuffer();
        activeTooltip = new Tooltip();

        inventoryFrame = document.rootVisualElement.Q("InventoryFrame");
        craftMenu = document.rootVisualElement.Q("CraftMenu");

        hoverBuffer.tempStackLabel = document.rootVisualElement.Q("tempStack") as Label;

        searchBar = new SearchTextField(inventoryFrame.Q("Top").Q("Search") as TextField);

        document.rootVisualElement.Query<Button>().ToList().ForEach(x => {
            x.RegisterCallback<ClickEvent>(ButtonClick);
        });

        itemsList = inventoryFrame.Q("Items").Q("ItemsList") as ListView;
        equipmentList = inventoryFrame.Q("Items").Q("EquipmentList") as ListView;
        toolsList = inventoryFrame.Q("Items").Q("Hotbar") as ListView;
        hotbarList = document.rootVisualElement.Q("ToolsList") as ListView;

        recipesList = craftMenu.Q("recipesList") as ListView;
        craftsList = craftMenu.Q("craftsList") as ListView;

        void craftMenuHide() 
        {
            recipesList.ClearSelection();
        }

        Menu.Objects = new Menu[] {
            new Menu(inventoryFrame),
            new Menu(craftMenu, craftMenuHide)
        };

        foreach (Menu menu in Menu.Objects)
            menu.Hide();

        document.rootVisualElement.RegisterCallback<PointerOverEvent>(activeTooltip.OnPointerOver, TrickleDown.NoTrickleDown);

        InitializeInventory();

        InitializeHotbarList();

        InitializeCraftMenu();

        InitializeLocalizedStrings(document);
    }

    void Awake()
    {
        curInterface = this;

        localizedStrings = new LocalizedStrings();

        InitializeDocument();
    }

    void Start() 
    {
        GameInterface.controls = ResourcesManager.Instance.globalConfig.playerSettings.controls;
    }

    void Update()
    {
        bool hasTempStack = hoverBuffer.tempStack.id != string.Empty;

        hoverBuffer.tempStackLabel.visible = hasTempStack || activeTooltip.active;

        bool typing = document.rootVisualElement.focusController.focusedElement is TextField;

        if (!typing)
        {
            if (Input.GetKeyDown(GameInterface.controls.inventory))
            {
                Menu.VisibleMenu(inventoryFrame);
            }
            else if (Input.GetKeyDown(GameInterface.controls.craft))
            {
                SetCraftMenuList(CraftRecipe.CraftType.Hand);
                Menu.VisibleMenu(craftMenu);
            }
        }

        if (hoverBuffer.tempStackLabel.visible) 
        {
            Vector3 mousePosition = Input.mousePosition;

            Vector2 mousePositionCorrected = new Vector2(mousePosition.x + 2, Screen.height - mousePosition.y - 2);
            mousePositionCorrected = RuntimePanelUtils.ScreenToPanel(document.rootVisualElement.panel, mousePositionCorrected);

            hoverBuffer.tempStackLabel.style.left = mousePositionCorrected.x;
            hoverBuffer.tempStackLabel.style.top = mousePositionCorrected.y;

            string text = string.Empty;
            if (hasTempStack)
            {
                text = hoverBuffer.labelText;
            }
            else if (activeTooltip.active)
            {
                text = activeTooltip.text;
            }
            hoverBuffer.tempStackLabel.text = text;
        }
        if (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1)) 
        {
            if (hoverBuffer.active && !hasTempStack)
            {
                int count = Input.GetMouseButtonDown(0) ? hoverBuffer.stack.count : (hoverBuffer.stack.count + 1) / 2;
                hoverBuffer.usedList = hoverBuffer.list;
                
                hoverBuffer.tempStack.id = hoverBuffer.stack.id;
                hoverBuffer.tempStack.count = count;

                LocalizedString localized = localizedStrings.GetItemLocalisation(hoverBuffer.stack.id);

                localized.GetLocalizedStringAsync().Completed += handle => {
                    hoverBuffer.labelText = $"{handle.Result} ({hoverBuffer.tempStack.count})";
                };

                currentInventory.AddToList(hoverBuffer.list, hoverBuffer.stack.id, -count);
                hoverBuffer.listView.RefreshItems();

                hoverBuffer.active = false;
            } 
            else if (hoverBuffer.selectedListView != null && hasTempStack) 
            {
                List<Character.ItemsStack> items = hoverBuffer.selectedListView.itemsSource as List<Character.ItemsStack>;

                if (hoverBuffer.selectedListView == toolsList && items.Count >= 3) 
                {
                    currentInventory.AddToList(hoverBuffer.usedList, hoverBuffer.tempStack.id, hoverBuffer.tempStack.count);
                    hoverBuffer.tempStack.id = string.Empty;

                    hoverBuffer.listView.RefreshItems();
                    return;
                }

                currentInventory.AddToList(items, hoverBuffer.tempStack.id, hoverBuffer.tempStack.count);
                hoverBuffer.tempStack.id = string.Empty;

                hoverBuffer.selectedListView.RefreshItems();
            }
        }
    }
}