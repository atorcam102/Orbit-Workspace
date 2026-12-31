using System;

namespace Orbit.Core
{
    [Serializable]
    public sealed class RoutineStep
    {
        public string text;
        public string translation;
        public int minutes;
        public string timerName;
        public string timerNameEs;

        public RoutineStep(string text, string translation = "", int minutes = 0,
            string timerName = "", string timerNameEs = "")
        {
            this.text = text;
            this.translation = translation;
            this.minutes = minutes;
            this.timerName = timerName;
            this.timerNameEs = timerNameEs;
        }

        public string Text(bool spanish) => spanish && !string.IsNullOrEmpty(translation) ? translation : text;
        public bool Valid => Routine.ValidText(text, Routine.TextLimit) &&
            (string.IsNullOrEmpty(translation) || Routine.ValidText(translation, Routine.TextLimit)) &&
            (string.IsNullOrEmpty(timerName) || Routine.ValidText(timerName, Routine.TitleLimit)) &&
            (string.IsNullOrEmpty(timerNameEs) || Routine.ValidText(timerNameEs, Routine.TitleLimit)) &&
            minutes >= 0 && minutes <= Countdown.Limit;
    }

    [Serializable]
    public sealed class Routine
    {
        public const int TitleLimit = 24;
        public const int TextLimit = 72;
        public const int StepLimit = 8;
        public const int CoverCount = 7;
        public string id;
        public string title;
        public int cover;
        public string translation;
        public RoutineStep[] steps;

        public Routine(string id, string title, string translation, params RoutineStep[] steps)
        {
            this.id = id;
            this.title = title;
            this.translation = translation;
            this.steps = steps;
        }

        public string Title(bool spanish) => spanish && !string.IsNullOrEmpty(translation) ? translation : title;
        public static bool ValidText(string value, int limit) => !string.IsNullOrWhiteSpace(value)
            && value.Length <= limit && value.IndexOfAny(new[] { '\n', '\r', '\0' }) < 0;
        public bool Valid => ValidText(id, 32) && ValidText(title, TitleLimit) &&
            cover >= 0 && cover < CoverCount &&
            (string.IsNullOrEmpty(translation) || ValidText(translation, TitleLimit)) &&
            steps != null && steps.Length > 0 && steps.Length <= StepLimit &&
            Array.TrueForAll(steps, s => s != null && s.Valid);

        // A copy becomes a personal routine in the chosen language. Edits never mutate the originals.
        public Routine Draft(bool spanish)
        {
            var copy = Array.ConvertAll(steps, step => new RoutineStep(step.Text(spanish), minutes: step.minutes));
            return new Routine(Guid.NewGuid().ToString("N"), Title(spanish), "", copy) { cover = cover };
        }
    }

    public static class RoutineLibrary
    {
        public static readonly Routine[] Originals =
        {
            new Routine("tea", "Iced tea", "Té helado",
                new RoutineStep("Put a tea bag in your mug.", "Pon una bolsita de té en la taza."),
                new RoutineStep("Let the tea steep in hot water.", "Deja reposar el té en agua caliente.",
                    3, "Steeping", "Infusión"),
                new RoutineStep("Take the tea bag out.", "Retira la bolsita de té."),
                new RoutineStep("Let the tea cool before adding ice.", "Deja enfriar el té antes de añadir hielo.",
                    10, "Cooling", "Enfriado"),
                new RoutineStep("Serve over ice with a slice of lemon.", "Sirve con hielo y una rodaja de limón.")) { cover = 1 },
            new Routine("bag", "Pack a bag", "Hacer la maleta",
                new RoutineStep("Pack a change of clothes.", "Guarda una muda de ropa."),
                new RoutineStep("Add your wash bag.", "Añade el neceser."),
                new RoutineStep("Pack your charger.", "Guarda el cargador."),
                new RoutineStep("Check your ID and tickets.", "Revisa el DNI y los billetes."),
                new RoutineStep("Grab your wallet and keys.", "Coge la cartera y las llaves.")) { cover = 2 },
            new Routine("tidy", "Tidy up", "Ordenar la casa",
                new RoutineStep("Pick one small area to tidy up.", "Elige una zona pequeña para ordenar.",
                    10, "Tidying", "Ordenar"),
                new RoutineStep("Clear the surface.", "Despeja la superficie."),
                new RoutineStep("Put away the things that belong here.", "Coloca cada cosa en su sitio."),
                new RoutineStep("Take the rest back to their rooms.", "Lleva lo demás a su habitación."),
                new RoutineStep("Wipe the surface and put the cloth away.", "Limpia la superficie y guarda el paño.")) { cover = 3 }
        };
    }
}
