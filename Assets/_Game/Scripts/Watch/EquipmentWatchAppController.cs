using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

internal sealed class EquipmentWatchAppController : IWatchAppController
{
    private const string RodType = "rod";
    private const string KatanaType = "katana";

    private readonly string appId;
    private readonly WatchScreenRouter router;
    private readonly VisualElement screen;
    private readonly Func<Inventory> inventoryProvider;
    private readonly RenderTexture renderTexture;
    private readonly ModelPreviewSpawner spawner;
    private readonly List<Equipment> buyableEquipment;
    private readonly Action playPurchaseSound;
    private readonly Action playSelectSound;

    private VisualElement buttonStack;
    private VisualElement previewSlot;
    private Button priceButton;
    private Equipment currentSelectedItem;

    public EquipmentWatchAppController(
        string appId,
        WatchScreenRouter router,
        VisualElement screen,
        Func<Inventory> inventoryProvider,
        RenderTexture renderTexture,
        ModelPreviewSpawner spawner,
        List<Equipment> buyableEquipment,
        Action playPurchaseSound,
        Action playSelectSound
    )
    {
        this.appId = appId;
        this.router = router;
        this.screen = screen;
        this.inventoryProvider = inventoryProvider;
        this.renderTexture = renderTexture;
        this.spawner = spawner;
        this.buyableEquipment = buyableEquipment;
        this.playPurchaseSound = playPurchaseSound;
        this.playSelectSound = playSelectSound;
    }

    public string AppId => appId;

    public void Bind()
    {
        buttonStack = screen?.Q<VisualElement>("button-stack");
        previewSlot = screen?.Q<VisualElement>("model-preview-slot");
        priceButton = screen?.Q<Button>("price-button");

        if (priceButton != null)
        {
            priceButton.style.display = DisplayStyle.None;
            priceButton.RegisterCallback<ClickEvent>(HandlePurchaseClicked);
        }
    }

    public void Open()
    {
        currentSelectedItem = null;

        if (priceButton != null)
        {
            priceButton.style.display = DisplayStyle.None;
            priceButton.SetEnabled(false);
        }

        if (buttonStack != null)
        {
            new EquipmentButtons(buttonStack, buyableEquipment, OnEquipmentSelected);
        }

        router.ShowAppScreen(screen);
    }

    public void Close()
    {
        ShowModel(null);
        currentSelectedItem = null;

        if (priceButton != null)
        {
            priceButton.style.display = DisplayStyle.None;
        }

        WatchUiUtility.SetVisible(screen, false);
    }

    public bool HandleBack()
    {
        return false;
    }

    public void Dispose()
    {
        if (priceButton != null)
        {
            priceButton.UnregisterCallback<ClickEvent>(HandlePurchaseClicked);
        }

        buttonStack?.Clear();
    }

    public void ShowModel(Equipment equipment)
    {
        if (spawner == null)
        {
            return;
        }

        if (equipment == null)
        {
            spawner.ShowModel(null, string.Empty);
            return;
        }

        spawner.ShowModel(equipment.uiModel, equipment.type);
    }

    private void OnEquipmentSelected(Equipment equipment)
    {
        if (equipment == null)
        {
            return;
        }

        Debug.Log($"[Carousel] Selected equipment {equipment.name}");
        playSelectSound?.Invoke();
        currentSelectedItem = equipment;

        if (previewSlot != null && renderTexture != null)
        {
            previewSlot.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(renderTexture));
        }

        ShowModel(equipment);
        ShowPrice(equipment);
    }

    private void HandlePurchaseClicked(ClickEvent evt)
    {
        if (currentSelectedItem == null)
        {
            return;
        }

        Inventory inventory = inventoryProvider?.Invoke();
        if (inventory == null)
        {
            Debug.LogWarning("[Carousel] Inventory missing; cannot purchase equipment.");
            return;
        }

        if (currentSelectedItem.purchasedBefore)
        {
            ShowPrice(currentSelectedItem);
            return;
        }

        if (inventory.CheckBalance() < currentSelectedItem.price)
        {
            Debug.LogWarning("[Carousel] Not enough money to purchase the item");
            ShowPrice(currentSelectedItem);
            return;
        }

        inventory.UpdateBalance(-currentSelectedItem.price);
        playPurchaseSound?.Invoke();
        currentSelectedItem.purchasedBefore = true;
        EquipPurchasedItem(inventory, currentSelectedItem);
        ShowPrice(currentSelectedItem);
    }

    private void EquipPurchasedItem(Inventory inventory, Equipment equipment)
    {
        if (equipment.type == RodType)
        {
            inventory.fishingRod = equipment;
            if (EquipmentSpawner.instance != null)
            {
                EquipmentSpawner.instance.SwapRod();
            }
            return;
        }

        if (equipment.type == KatanaType)
        {
            inventory.katana = equipment;
            if (EquipmentSpawner.instance != null)
            {
                EquipmentSpawner.instance.SwapKatana();
            }
            return;
        }

        Debug.LogWarning($"[Carousel] Unknown equipment type: {equipment.type}");
    }

    private void ShowPrice(Equipment equipment)
    {
        if (priceButton == null || equipment == null)
        {
            return;
        }

        Inventory inventory = inventoryProvider?.Invoke();
        bool canBuy = !equipment.purchasedBefore &&
            inventory != null &&
            inventory.CheckBalance() >= equipment.price;

        priceButton.style.display = DisplayStyle.Flex;
        priceButton.SetEnabled(canBuy);
        priceButton.text = equipment.purchasedBefore ? "Bought!" : $"Buy - ${equipment.price}";
    }
}
