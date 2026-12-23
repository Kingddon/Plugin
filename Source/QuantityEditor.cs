using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Universe;
using Verse;

namespace UniverseStationShopQuantity
{
    [StaticConstructorOnStartup]
    internal static class QuantityEditorPatch
    {
        private static readonly FieldInfo SelectedField = AccessTools.Field(typeof(StationShopView), "sel");
        private static readonly FieldInfo SellingField = AccessTools.Field(typeof(StationShopView), "selling");
        private static readonly FieldInfo QuantityField = AccessTools.Field(typeof(StationShopView), "qty");
        private static readonly MethodInfo HaveMethod = AccessTools.Method(typeof(StationShopView), "Have", new[] { typeof(ThingDef) });
        private static readonly MethodInfo InCartMethod = AccessTools.Method(typeof(StationShopView), "InCart", new[] { typeof(ThingDef), typeof(bool) });

        static QuantityEditorPatch()
        {
            if (SelectedField == null || SellingField == null || QuantityField == null || HaveMethod == null || InCartMethod == null)
            {
                Log.Error("[Universe Station Shop Quantity Input] Could not find the station shop quantity members.");
                return;
            }

            MethodInfo target = AccessTools.Method(typeof(StationShopView), "DetailBox");
            if (target == null)
            {
                Log.Error("[Universe Station Shop Quantity Input] Could not find StationShopView.DetailBox.");
                return;
            }

            new Harmony("local.universe.stationshopquantityinput")
                .Patch(target, transpiler: new HarmonyMethod(typeof(QuantityEditorPatch), nameof(Transpiler)));
        }

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> code = instructions.ToList();
            MethodInfo formatQuantity = AccessTools.Method(typeof(StationShopView), "Num", new[] { typeof(float) });
            MethodInfo clickHandler = AccessTools.Method(typeof(QuantityEditorPatch), nameof(ClickQuantity));
            int matches = 0;

            for (int i = 4; i < code.Count; i++)
            {
                MethodInfo calledMethod = code[i].operand as MethodInfo;
                if (code[i].opcode != OpCodes.Call || calledMethod != formatQuantity)
                {
                    continue;
                }

                FieldInfo loadedField = code[i - 2].operand as FieldInfo;
                if (code[i - 2].opcode != OpCodes.Ldfld || loadedField == null || loadedField.Name != "qty")
                {
                    continue;
                }

                CodeInstruction quantityRect = code[i - 4];
                if (!IsLocalLoad(quantityRect.opcode))
                {
                    continue;
                }

                int labelCall = -1;
                for (int j = i + 1; j < Math.Min(i + 24, code.Count); j++)
                {
                    MethodInfo candidate = code[j].operand as MethodInfo;
                    if (code[j].opcode == OpCodes.Call &&
                        candidate != null &&
                        candidate.DeclaringType != null &&
                        candidate.DeclaringType.FullName == "Universe.TerminalUI" &&
                        candidate.Name == "Label" &&
                        candidate.GetParameters().Length == 8)
                    {
                        labelCall = j;
                        break;
                    }
                }

                if (labelCall < 0)
                {
                    throw new InvalidOperationException("Could not locate the station shop quantity label.");
                }

                code.InsertRange(labelCall + 1, new[]
                {
                    new CodeInstruction(OpCodes.Ldarg_0),
                    new CodeInstruction(quantityRect.opcode, quantityRect.operand),
                    new CodeInstruction(OpCodes.Call, clickHandler)
                });
                matches++;
                i = labelCall + 3;
            }

            if (matches != 1)
            {
                throw new InvalidOperationException("Expected one station shop quantity label, found " + matches + ".");
            }

            return code;
        }

        private static bool IsLocalLoad(OpCode opcode)
        {
            return opcode == OpCodes.Ldloc ||
                   opcode == OpCodes.Ldloc_S ||
                   opcode == OpCodes.Ldloc_0 ||
                   opcode == OpCodes.Ldloc_1 ||
                   opcode == OpCodes.Ldloc_2 ||
                   opcode == OpCodes.Ldloc_3;
        }

        private static void ClickQuantity(StationShopView view, Rect quantityRect)
        {
            if (!Widgets.ButtonInvisible(quantityRect))
            {
                return;
            }

            ThingDef selected = SelectedField.GetValue(view) as ThingDef;
            bool selling = (bool)SellingField.GetValue(view);
            int available = AvailableQuantity(view, selected, selling);
            if (selected == null || available < 1)
            {
                return;
            }

            int current = (int)QuantityField.GetValue(view);
            Find.WindowStack.Add(new Dialog_StationShopQuantity(view, selected, selling, current));
        }

        internal static int AvailableQuantity(StationShopView view, ThingDef selected, bool selling)
        {
            if (selected == null)
            {
                return 0;
            }

            int have = (int)HaveMethod.Invoke(view, new object[] { selected });
            int inCart = (int)InCartMethod.Invoke(view, new object[] { selected, selling });
            return Math.Max(0, have - inCart);
        }

        internal static bool TrySetQuantity(StationShopView view, ThingDef selected, bool selling, int quantity, out string error)
        {
            ThingDef currentSelection = SelectedField.GetValue(view) as ThingDef;
            bool currentSelling = (bool)SellingField.GetValue(view);
            if (currentSelection != selected || currentSelling != selling)
            {
                error = "The selected item changed. Close this window and try again.";
                return false;
            }

            int available = AvailableQuantity(view, selected, selling);
            if (quantity < 1 || quantity > available)
            {
                error = "Available quantity changed. Enter a value from 1 to " + available + ".";
                return false;
            }

            QuantityField.SetValue(view, quantity);
            error = null;
            return true;
        }
    }

    internal sealed class Dialog_StationShopQuantity : Window
    {
        private readonly StationShopView view;
        private readonly ThingDef selected;
        private readonly bool selling;
        private string input;
        private string error;

        public Dialog_StationShopQuantity(StationShopView view, ThingDef selected, bool selling, int current)
        {
            this.view = view;
            this.selected = selected;
            this.selling = selling;
            input = current.ToString(CultureInfo.InvariantCulture);

            forcePause = false;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = false;
            doCloseX = true;
            doCloseButton = false;
            onlyOneOfTypeAllowed = true;
        }

        public override Vector2 InitialSize => new Vector2(380f, 230f);

        public override void OnAcceptKeyPressed()
        {
            Event.current.Use();
            TryApply();
        }

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.Label(new Rect(0f, 0f, inRect.width, 30f), "Enter quantity to add");
            Widgets.Label(new Rect(0f, 34f, inRect.width, 24f), "Available items are limited by current stock or inventory.");

            Rect inputRect = new Rect(0f, 66f, inRect.width, 34f);
            input = Widgets.TextField(inputRect, input);

            int available = QuantityEditorPatch.AvailableQuantity(view, selected, selling);
            bool parsed = long.TryParse(input, NumberStyles.None, CultureInfo.InvariantCulture, out long parsedQuantity);
            if (parsed && available > 0 && parsedQuantity > available)
            {
                parsedQuantity = available;
                input = available.ToString(CultureInfo.InvariantCulture);
                error = null;
            }

            bool valid = parsed && parsedQuantity >= 1 && parsedQuantity <= available;
            if (!valid)
            {
                string message = available > 0
                    ? "Enter a whole number from 1 to " + available + "."
                    : "No items are currently available.";
                Widgets.Label(new Rect(0f, 104f, inRect.width, 24f), error ?? message);
            }
            else if (!string.IsNullOrEmpty(error))
            {
                Widgets.Label(new Rect(0f, 104f, inRect.width, 24f), error);
            }

            Rect cancelRect = new Rect(inRect.width - 190f, 142f, 90f, 32f);
            Rect applyRect = new Rect(inRect.width - 96f, 142f, 96f, 32f);
            if (Widgets.ButtonText(cancelRect, "Cancel"))
            {
                Close(false);
                return;
            }

            GUI.enabled = valid;
            bool apply = Widgets.ButtonText(applyRect, "Apply");
            GUI.enabled = true;
            if (apply)
            {
                TryApply();
            }
        }

        private bool TryApply()
        {
            int available = QuantityEditorPatch.AvailableQuantity(view, selected, selling);
            if (!long.TryParse(input, NumberStyles.None, CultureInfo.InvariantCulture, out long quantity) ||
                quantity < 1 ||
                available < 1)
            {
                error = available > 0
                    ? "Enter a whole number from 1 to " + available + "."
                    : "No items are currently available.";
                return false;
            }

            if (quantity > available)
            {
                quantity = available;
                input = available.ToString(CultureInfo.InvariantCulture);
            }

            if (!QuantityEditorPatch.TrySetQuantity(view, selected, selling, (int)quantity, out error))
            {
                return false;
            }

            Close(false);
            return true;
        }
    }
}
