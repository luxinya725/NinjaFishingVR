using System.Collections.Generic;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.UIElements;
using System;

public class EquipmentButtons
{
    private VisualElement container;
    private List<Equipment> equipment;
    private VisualElement currentlySelectedButton = null;
    private Action<Equipment> onEquipmentSelected;

    // Pass the specific VisualElement where buttons should live
    public EquipmentButtons(VisualElement targetElement, 
                            List<Equipment> equipment,
                            Action<Equipment> onEquipmentSelected)
    {
        this.container = targetElement;
        this.equipment = equipment;
        this.onEquipmentSelected = onEquipmentSelected;

        CreateButtons();
    }

    private void CreateButtons()
    {
        Color normalColor = new Color(0f, 0.5f, 0.8f, 0.7f); // Dark Blue
        Color hoverColor = new Color(0f, 0.3f, 0.7f);  // Lighter Blue
        Color pressedColor = new Color(10/255f, 0, 145/255f, 0.97f); // Even darker blue
        container.Clear();

        for (int i = 0; i < this.equipment.Count; i++)
        {
            int index = i; // Local copy for the lambda
            VisualElement btn = new VisualElement();

            btn.style.backgroundColor = normalColor;
            btn.style.flexGrow = 1;
            btn.style.marginBottom = 5;

            btn.style.justifyContent = Justify.Center;
            btn.style.alignItems = Align.Center;

            Label label = new Label(equipment[i].name);
            label.style.color = Color.white;

            btn.Add(label);

            btn.RegisterCallback<PointerEnterEvent>(evt =>
            {
                if (btn != currentlySelectedButton)
                    btn.style.backgroundColor = hoverColor;
            });

            btn.RegisterCallback<PointerLeaveEvent>(evt =>
            {
                if (btn != currentlySelectedButton)
                    btn.style.backgroundColor = normalColor;
            });

            btn.RegisterCallback<ClickEvent>(evt =>
            {
                if (currentlySelectedButton != null)
                    currentlySelectedButton.style.backgroundColor = normalColor;

                currentlySelectedButton = btn;
                btn.style.backgroundColor = pressedColor;

                OnButtonClick(index);
                onEquipmentSelected?.Invoke(equipment[index]);
            });

            container.Add(btn);
        }
    }

    private void OnButtonClick(int id)
    {
        Debug.Log($"Button {id} clicked on the watch!");
    }
}
