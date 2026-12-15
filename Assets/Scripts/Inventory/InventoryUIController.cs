using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Runtime mobile-friendly inventory and crafting screen.
/// Add to the same GameObject as InventorySystem; assign CraftingSystem in Inspector.
/// ToggleInventory() can be wired to a mobile HUD button.
/// </summary>
public class InventoryUIController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private InventorySystem inventory;
    [SerializeField] private CraftingSystem crafting;
    [SerializeField] private EquipmentSystem equipment;
    [SerializeField] private QuickAccessBar quickAccess;
    [Header("Display")]
    [SerializeField] private int columns = 6;
    [SerializeField] private bool startClosed = true;
    [SerializeField] private Color panelColor = new Color(.055f, .07f, .075f, .97f);
    [SerializeField] private Color slotColor = new Color(.15f, .18f, .18f, 1f);

    private Canvas canvas;
    private GameObject root;
    private Transform slotsRoot;
    private Transform recipesRoot;
    private Text statusText;
    private Text titleText;
    private readonly List<Button> slotButtons = new List<Button>();
    private readonly List<Button> quickButtons = new List<Button>();
    private int selectedSlot = -1;
    private int draggingSlot = -1;
    private bool showingCrafting;
    private Font font;

    private void Awake()
    {
        if (!inventory) inventory = GetComponent<InventorySystem>();
        if (!crafting) crafting = GetComponent<CraftingSystem>();
        if (!equipment) equipment = GetComponent<EquipmentSystem>();
        if (!quickAccess) quickAccess = GetComponent<QuickAccessBar>();
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        BuildUI();
        SetVisible(!startClosed);
    }

    private void OnEnable()
    {
        if (inventory != null && inventory.OnInventoryChanged != null)
            inventory.OnInventoryChanged.AddListener(Refresh);
    }

    private void OnDisable()
    {
        if (inventory != null && inventory.OnInventoryChanged != null)
            inventory.OnInventoryChanged.RemoveListener(Refresh);
    }

    public void ToggleInventory() { SetVisible(root == null || !root.activeSelf); }
    public void OpenInventory() { SetVisible(true); showingCrafting = false; Refresh(); }
    public void OpenCrafting() { SetVisible(true); showingCrafting = true; Refresh(); }
    public void CloseInventory() { SetVisible(false); }

    private void SetVisible(bool value)
    {
        if (root != null) root.SetActive(value);
        if (value) Refresh();
    }

    private void BuildUI()
    {
        GameObject canvasObject = new GameObject("DEAD_WORLD_InventoryCanvas",
            typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(null, false);
        canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1170, 2532);
        scaler.matchWidthOrHeight = .5f;

        if (FindObjectOfType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            es.transform.SetParent(canvasObject.transform, false);
        }

        BuildQuickBar(canvas.transform);
        Button backpackHud = MakeButton("BackpackHUD", canvas.transform, "РЮКЗАК", new Vector2(.78f,.91f), new Vector2(.97f,.975f));
        backpackHud.onClick.AddListener(ToggleInventory);
        LootInteractionController lootController = GetComponent<LootInteractionController>();
        if (lootController != null)
        {
            Button pickupHud = MakeButton("PickupHUD", canvas.transform, "ПОДОБРАТЬ", new Vector2(.03f,.91f), new Vector2(.25f,.975f));
            pickupHud.onClick.AddListener(lootController.Interact);
        }
        root = MakeUI("InventoryPanel", canvas.transform, panelColor, Vector2.zero, Vector2.one);
        RectTransform panel = root.GetComponent<RectTransform>();
        panel.offsetMin = new Vector2(24, 90);
        panel.offsetMax = new Vector2(-24, -90);

        titleText = MakeText("Title", root.transform, "РЮКЗАК", 42, TextAnchor.MiddleLeft);
        Place(titleText.rectTransform, new Vector2(.05f,.91f), new Vector2(.95f,.99f));

        Button close = MakeButton("Close", root.transform, "✕", new Vector2(.88f,.91f), new Vector2(.97f,.99f));
        close.onClick.AddListener(CloseInventory);

        Button bagTab = MakeButton("BagTab", root.transform, "РЮКЗАК", new Vector2(.05f,.83f), new Vector2(.48f,.90f));
        bagTab.onClick.AddListener(() => { showingCrafting = false; Refresh(); });
        Button craftTab = MakeButton("CraftTab", root.transform, "КРАФТ", new Vector2(.52f,.83f), new Vector2(.95f,.90f));
        craftTab.onClick.AddListener(() => { showingCrafting = true; Refresh(); });

        GameObject slotsPanel = MakeUI("SlotsPanel", root.transform, new Color(.02f,.025f,.03f,.7f),
            new Vector2(.05f,.28f), new Vector2(.95f,.81f));
        GridLayoutGroup grid = slotsPanel.AddComponent<GridLayoutGroup>();
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = Mathf.Max(1, columns);
        grid.spacing = new Vector2(10,10);
        grid.padding = new RectOffset(12,12,12,12);
        grid.cellSize = new Vector2(132,132);
        slotsRoot = slotsPanel.transform;

        GameObject recipePanel = MakeUI("RecipesPanel", root.transform, new Color(.02f,.025f,.03f,.7f),
            new Vector2(.05f,.28f), new Vector2(.95f,.81f));
        recipesRoot = recipePanel.transform;

        statusText = MakeText("Status", root.transform, "Выбери предмет", 27, TextAnchor.MiddleLeft);
        Place(statusText.rectTransform, new Vector2(.05f,.16f), new Vector2(.95f,.25f));

        Button action = MakeButton("Action", root.transform, "ПЕРЕМЕСТИТЬ / ИСПОЛЬЗОВАТЬ", new Vector2(.05f,.05f), new Vector2(.95f,.14f));
        action.onClick.AddListener(HandleSelectedAction);

        for (int i=0; i<inventory.SlotCount; i++)
        {
            int index=i;
            Button b=MakeButton("Slot_"+i, slotsRoot, "ПУСТО", Vector2.zero, Vector2.one);
            b.GetComponent<Image>().color=slotColor;
            b.onClick.AddListener(()=>SelectSlot(index));
            slotButtons.Add(b);
        }
        RefreshQuickBar();
        Refresh();
    }

    private void BuildQuickBar(Transform parent)
    {
        GameObject bar = MakeUI("QuickAccessHUD", parent, new Color(.02f,.025f,.03f,.78f), new Vector2(.08f,.015f), new Vector2(.92f,.085f));
        for (int i = 0; i < 6; i++)
        {
            int index = i;
            float width = 1f / 6f;
            Button button = MakeButton("QuickSlot_" + i, bar.transform, "—", new Vector2(i * width, 0f), new Vector2((i + 1) * width, 1f));
            button.onClick.AddListener(() => { if (quickAccess != null) quickAccess.UseSlot(index); RefreshQuickBar(); });
            quickButtons.Add(button);
        }
    }

    private void RefreshQuickBar()
    {
        for (int i = 0; i < quickButtons.Count; i++)
        {
            string id = quickAccess != null ? quickAccess.GetSlotItemId(i) : "";
            Text label = quickButtons[i].GetComponentInChildren<Text>();
            label.text = string.IsNullOrEmpty(id) ? (i + 1) + "\n—" : (i + 1) + "\n" + ShortName(inventory.GetItemName(id));
        }
    }

    private void Refresh()
    {
        if (root == null || inventory == null) return;
        RefreshQuickBar();
        titleText.text = showingCrafting ? "МАСТЕРСКАЯ" : "РЮКЗАК";
        slotsRoot.gameObject.SetActive(!showingCrafting);
        recipesRoot.gameObject.SetActive(showingCrafting);
        if (!showingCrafting)
        {
            for(int i=0;i<slotButtons.Count;i++)
            {
                InventorySlot slot=inventory.GetSlot(i);
                Text label=slotButtons[i].GetComponentInChildren<Text>();
                bool empty=slot==null || string.IsNullOrEmpty(slot.itemId);
                label.text=empty ? "—" : ShortName(inventory.GetItemName(slot.itemId))+"\n×"+slot.amount;
                slotButtons[i].GetComponent<Image>().color =
                    i==selectedSlot ? new Color(.55f,.35f,.12f,1f) : slotColor;
            }
        }
        else BuildRecipeList();
    }

    private void BuildRecipeList()
    {
        for(int i=recipesRoot.childCount-1;i>=0;i--) Destroy(recipesRoot.GetChild(i).gameObject);
        if(crafting==null)
        {
            MakeText("NoCraft",recipesRoot,"Добавь CraftingSystem и рецепты в Inspector",28,TextAnchor.MiddleCenter);
            return;
        }
        for(int i=0;i<crafting.RecipeCount;i++)
        {
            int index=i;
            bool can=crafting.CanCraft(i);
            string recipeName=crafting.GetRecipeName(i);
            Button b=MakeButton("Recipe_"+i,recipesRoot,recipeName+(can?"  ✓":"  🔒"),
                new Vector2(.04f,1f-(i+1)*.15f),new Vector2(.96f,1f-i*.15f));
            b.GetComponent<Image>().color=can?new Color(.18f,.31f,.22f,1):slotColor;
            b.onClick.AddListener(()=>Craft(index));
        }
    }

    private void Craft(int index)
    {
        bool ok=crafting!=null && crafting.Craft(index);
        statusText.text=ok?"Создано: "+crafting.GetRecipeName(index):"Не хватает ресурсов или места";
        Refresh();
    }

    private void SelectSlot(int index)
    {
        if(selectedSlot<0) { selectedSlot=index; statusText.text="Выбран слот "+(index+1)+". Выбери второй слот для перемещения."; }
        else if(selectedSlot==index) { selectedSlot=-1; statusText.text="Выбор снят"; }
        else
        {
            inventory.MoveOrMergeSlot(selectedSlot,index);
            selectedSlot=-1;
            statusText.text="Слоты обновлены";
        }
        Refresh();
    }

    private void HandleSelectedAction()
    {
        if(selectedSlot<0) { statusText.text="Сначала выбери слот"; return; }
        InventorySlot slot=inventory.GetSlot(selectedSlot);
        if(slot==null || string.IsNullOrEmpty(slot.itemId)) { statusText.text="Слот пуст"; return; }
        string selectedName = inventory.GetItemName(slot.itemId);
        if (equipment != null && equipment.EquipFromInventory(selectedSlot))
            statusText.text = "Экипировано: " + selectedName;
        else
            statusText.text = selectedName + " ×" + slot.amount + " в рюкзаке. Для перемещения выбери другую ячейку.";
        selectedSlot=-1;
        Refresh();
    }

    private string ShortName(string value)
    {
        if(string.IsNullOrEmpty(value)) return "?";
        return value.Length>13 ? value.Substring(0,12)+"…" : value;
    }

    private GameObject MakeUI(string name,Transform parent,Color color,Vector2 min,Vector2 max)
    {
        GameObject go=new GameObject(name,typeof(RectTransform),typeof(Image));
        go.transform.SetParent(parent,false);
        RectTransform rt=go.GetComponent<RectTransform>(); rt.anchorMin=min; rt.anchorMax=max; rt.offsetMin=Vector2.zero; rt.offsetMax=Vector2.zero;
        go.GetComponent<Image>().color=color; return go;
    }

    private Text MakeText(string name,Transform parent,string value,int size,TextAnchor anchor)
    {
        GameObject go=new GameObject(name,typeof(RectTransform),typeof(Text));
        go.transform.SetParent(parent,false);
        Text t=go.GetComponent<Text>(); t.font=font; t.text=value; t.fontSize=size; t.color=Color.white; t.alignment=anchor; t.horizontalOverflow=HorizontalWrapMode.Wrap; t.verticalOverflow=VerticalWrapMode.Overflow;
        return t;
    }

    private Button MakeButton(string name,Transform parent,string value,Vector2 min,Vector2 max)
    {
        GameObject go=MakeUI(name,parent,slotColor,min,max);
        Button button=go.AddComponent<Button>();
        Text t=MakeText("Label",go.transform,value,25,TextAnchor.MiddleCenter);
        RectTransform rt=t.rectTransform; rt.anchorMin=Vector2.zero; rt.anchorMax=Vector2.one; rt.offsetMin=new Vector2(5,5); rt.offsetMax=new Vector2(-5,-5);
        return button;
    }

    private void Place(RectTransform rt,Vector2 min,Vector2 max)
    {
        rt.anchorMin=min; rt.anchorMax=max; rt.offsetMin=Vector2.zero; rt.offsetMax=Vector2.zero;
    }
}
