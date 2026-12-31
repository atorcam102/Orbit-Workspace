using System;
using Orbit.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbit.Runtime
{
    internal sealed partial class QuickBoard
    {
        private void SpaceList(int page = 0)
        {
            var body = Page("space-list", T("Spaces", "Espacios"), Home);
            int last = (spaces.records.Count - 1) / 4;
            page = Mathf.Clamp(page, 0, last);
            new Control(launcher.Header, "create-space", Mark.Plus, T("New", "Crear"), () =>
                ShortName(T("New space", "Nuevo espacio"), T("Studio…", "Estudio…"), "", () => SpaceList(page),
                    title =>
                    {
                        spaces.records.Add(new SpaceRecord {title = title});
                        OpenSpace(spaces.records.Count - 1);
                    })).SetEnabled(spaces.records.Count < SpaceVisits.Limit && CanSwitch);
            for (int i = page * 4; i < Mathf.Min(spaces.records.Count, page * 4 + 4); i++)
            {
                int id = i;
                var row = Ui.Box(body, "space-entry");
                var select = new Control(row, "open-space-" + id, SpaceIcon(id), SpaceName(id),
                    () => OpenSpace(id), "space-action");
                select.EnableInClassList("selected", id == spaces.active);
                select.SetEnabled(CanSwitch);
                string hint = id == spaces.active ? T("Current", "Actual") :
                    spaces.records[id].linked ? T("Nearby", "Por cercanía") :
                    boards[id] == null ? T("Starter", "Plantilla") :
                    boards[id].cards.Count + T(" saved", " guardados");
                Ui.Label(select, hint, "space-status");
                new Control(row, "edit-space-" + id, Mark.Sliders, "", () => SpaceSettings(id), "round")
                    .tooltip = T("Space settings", "Configurar espacio");
            }
            if (last > 0) Pager(body, page, last, SpaceList);
            else Ui.Label(body, T("Each space keeps its panels, pins and timers.",
                "Cada espacio conserva sus paneles, ubicaciones y relojes."), "board-tip");
        }

        private static Mark SpaceIcon(int id) => id == 0 ? Mark.Orbit : id == 1 ? Mark.List :
            id == 2 ? Mark.Clock : id == 3 ? Mark.Moon : Mark.Layers;

        private void SpaceSettings(int id)
        {
            var entry = spaces.records[id];
            Action cancel = () => SpaceList(id / 4);
            var body = Page("space-settings", SpaceName(id), cancel);
            new Control(launcher.Header, "rename-space", Mark.Edit, "", () =>
                ShortName(T("Rename space", "Cambiar nombre"), "", SpaceName(id), () => SpaceSettings(id),
                    title =>
                    {
                        entry.title = title;
                        LocalSnapshot.Write(SpaceKey, spaces);
                        SpaceSettings(id);
                    }), "round").tooltip = T("Rename", "Cambiar nombre");
            var hero = Ui.Box(body, "near-hero");
            hero.Add(new OrbitIcon(entry.linked ? Mark.Locate : Mark.Layers));
            Ui.Label(hero, entry.linked ? T("Open on arrival", "Abrir al llegar") :
                T("Open by hand", "Abrir manualmente"), "near-title");
            var info = Ui.Label(body, Device ?
                T("Save where you stand. After leaving, come back within 1.15 m to switch spaces. Open menus stay put.",
                  "Guarda donde estás. Aléjate y vuelve a menos de 1,15 m para cambiar de espacio. Los menús abiertos se respetan.") :
                T("Save the camera position in this desktop simulation. You can always switch manually.",
                  "Guarda la posición de la cámara en esta simulación de escritorio. Siempre puedes cambiar de espacio a mano."), "near-description");
            var row = Ui.Box(body, "pair");
            bool forget = false;
            Control link = null;
            link = new Control(row, "space-link", Mark.Pin, entry.linked ? T("Unlink", "Desvincular") :
                T("Use my position", "Usar mi posición"), Link);
            link.SetEnabled(CanSwitch);
            new Control(row, "visit-space", Mark.Forward, T("Open space", "Abrir espacio"),
                () => OpenSpace(id), "accent").SetEnabled(CanSwitch);
            async void Link()
            {
                if (!CanSwitch) return;
                var pose = PanelSpacing.View(session.Camera.transform);
                if (!entry.linked)
                {
                    for (int i = 0; i < spaces.records.Count; i++)
                    {
                        var other = spaces.records[i];
                        if (other.linked && other.center.Locate(session.Room, out var point) &&
                            Vector3.Distance(pose.position, point) < 2 * SpaceVisits.Enter)
                        {
                            info.text = T("Move at least 2.3 m away from ", "Aléjate al menos 2,3 m de ") + SpaceName(i) + ".";
                            return;
                        }
                    }
                }
                spaceOperation = true;
                back = null;
                launcher.Header.SetEnabled(false);
                body.SetEnabled(false);
                info.text = T("Updating the location…", "Actualizando la ubicación…");
                bool success;
                if (entry.linked)
                {
                    success = forget || await entry.center.Forget(session.Room);
                    if (success) { entry.linked = false; entry.center = null; }
                }
                else
                {
                    entry.center = await SavedPlace.Save(session.Room, SpaceName(id), pose);
                    success = entry.linked = entry.center != null;
                }
                if (disposed) return;
                spaceOperation = false;
                launcher.Header.SetEnabled(true);
                body.SetEnabled(true);
                back = cancel;
                if (success)
                {
                    visits.Reset(id);
                    LocalSnapshot.Write(SpaceKey, spaces);
                    SpaceSettings(id);
                }
                else if (entry.linked)
                {
                    forget = true;
                    info.text = T("PICO could not remove this anchor. You can forget the link in Orbit only.",
                        "PICO no ha podido borrar el anclaje. Puedes quitar solo el vínculo de Orbit.");
                    link.Set(Mark.Close, T("Forget link", "Quitar vínculo"));
                }
                else info.text = T("Check room tracking and try again.", "Comprueba el seguimiento y vuelve a intentarlo.");
            }
        }
    }
}
