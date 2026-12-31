using System;
using Orbit.Core;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private void ListTemplates(Action cancel)
        {
            var body = Page("list-templates-page", T("Start a list", "Empieza una lista"), cancel);
            Ui.Label(body, T("Choose one and edit it as you go.", "Elige una y cambia lo que quieras."), "board-tip");
            Add("groceries", T("Groceries", "La compra"), T("Milk", "Leche"), T("Bread", "Pan"),
                T("Eggs", "Huevos"), T("Fruit", "Fruta"));
            Add("leaving", T("Before leaving", "Antes de salir"), T("Keys", "Llaves"), T("Wallet", "Cartera"),
                T("Phone", "Móvil"), T("Lights off", "Apagar las luces"));
            Add("trip", T("Packing", "Para el viaje"), T("Travel documents", "Documentos"),
                T("Charger", "Cargador"), T("Clothes", "Ropa"), T("Toiletries", "Neceser"));

            void Add(string id, string title, params string[] items)
            {
                var button = Ui.Add(body, new Button(() =>
                {
                    var copy = new QuickCard {kind = CardKind.List};
                    if (!copy.SetText(title)) return;
                    foreach (var item in items)
                        if (!copy.SetItem(copy.items.Count, item)) return;
                    Show(copy);
                }) {name = "template-" + id}, "action");
                button.AddToClassList("list-template");
                button.Add(new OrbitIcon(Mark.List));
                var labels = Ui.Box(button, "template-detail");
                labels.pickingMode = PickingMode.Ignore;
                Ui.Label(labels, title, "template-title");
                Ui.Label(labels, string.Join("   ·   ", items), "template-items");
            }
        }

        private void RestartList(QuickCard card)
        {
            var body = Page("repeat-list", T("Use this list again?", "¿Repetir la lista?"), ShowCards);
            Ui.Label(body, Summary(card), "delete-title");
            Ui.Label(body, T("All items will be unchecked. Your edits and the panel's position are kept.",
                "Se desmarcarán todos los elementos. Conservarás los cambios y la posición del panel."), "board-tip");
            var row = Ui.Box(body, "pair");
            new Control(row, "cancel", Mark.None, T("Cancel", "Cancelar"), ShowCards);
            new Control(row, "confirm-reuse", Mark.Reset, T("Uncheck all", "Desmarcar todo"), () =>
            {
                foreach (var item in card.items) item.done = false;
                pages[card.slot] = 0;
                Commit(card);
            }, "accent");
        }
    }
}
