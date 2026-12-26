using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GravityShift.Tests
{
    /// <summary>Gestos con dedos simulados y compras del vestuario en la escena real.</summary>
    public sealed class WardrobeAndGestureTests
    {
        GameApp app;

        [UnitySetUp]
        public IEnumerator Open()
        {
            Progress.InMemory = true;
            yield return SceneManager.LoadSceneAsync("GravityShift");
            yield return null;
            app = Object.FindAnyObjectByType<GameApp>();
            app.Ranking.Service = null; // sin red ni petición de apodo
            while (app.Busy) yield return null;
        }

        [UnityTearDown]
        public IEnumerator Close()
        {
            Progress.InMemory = false;
            yield return null;
        }

        IEnumerator Play()
        {
            app.PlayCampaign(0);
            yield return null;
            while (app.Busy || app.Session.Level == null) yield return null;
            app.SkipIntro();
            while (!app.Session.Running) yield return null;
            Lift(Press(1, 0.8f, 0.4f));
            Assert.AreEqual(0, app.Robot.Gravity.FlipsUsed, "Un toque tardío para saltar la presentación no cuenta");
            yield return new WaitForSeconds(0.5f);
        }

        /// <summary>Apoya un dedo en un punto de la pantalla (0 a 1) sobre lo que haya encima.</summary>
        static PointerEventData Press(int finger, float x, float y)
        {
            var e = new PointerEventData(EventSystem.current) { pointerId = finger, position = new Vector2(Screen.width * x, Screen.height * y) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(e, hits);
            Assert.IsNotEmpty(hits, "Nada recibe el toque");
            e.pointerCurrentRaycast = e.pointerPressRaycast = hits[0];
            e.pointerPress = ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, e, ExecuteEvents.pointerDownHandler);
            e.pointerDrag = ExecuteEvents.GetEventHandler<IDragHandler>(hits[0].gameObject);
            return e;
        }

        static void Drag(PointerEventData e, float dx)
        {
            e.position += new Vector2(Screen.width * dx, 0);
            ExecuteEvents.Execute(e.pointerDrag, e, ExecuteEvents.dragHandler);
        }

        static void Lift(PointerEventData e) => ExecuteEvents.Execute(e.pointerPress, e, ExecuteEvents.pointerUpHandler);

        [UnityTest]
        public IEnumerator DeslizarMueveYTocarCambiaLaGravedad()
        {
            yield return Play();
            float x = app.Robot.transform.position.x;
            PointerEventData left = Press(1, 0.25f, 0.4f);
            yield return new WaitForSeconds(0.2f);
            Assert.AreEqual(0, app.Input.Move, 0.01f, "Apoyar el dedo no debe mover");
            Drag(left, 0.2f);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, app.Input.Move, 0.01f);

            // Con el primer dedo apoyado, un segundo toque a la derecha cambia la gravedad.
            int before = app.Robot.Gravity.FlipsUsed;
            Lift(Press(2, 0.8f, 0.4f));
            yield return null;
            Assert.AreEqual(before + 1, app.Robot.Gravity.FlipsUsed);
            Assert.AreEqual(1, app.Input.Move, 0.01f, "El segundo dedo no debe parar al robot");
            Assert.Greater(Object.FindAnyObjectByType<Robot>().GetComponentInChildren<RobotView>().transform.position.x, x);

            // Un gesto corto hacia atrás basta para dar la vuelta.
            Drag(left, -0.3f);
            yield return null;
            yield return null;
            Assert.Less(app.Input.Move, -0.3f);
            Lift(left);
            yield return null;
            Assert.AreEqual(0, app.Input.Move, 0.01f);
        }

        [UnityTest]
        public IEnumerator LosBotonesSustituyenALosGestos()
        {
            yield return Play();
            Progress.Buttons = true;
            app.ApplyControls();
            yield return null;
            var e = new PointerEventData(EventSystem.current) { position = new Vector2(Screen.width * 0.7f, Screen.height * 0.5f) };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(e, hits);
            Assert.IsFalse(hits.Exists(h => h.gameObject.GetComponent<FlipPad>() != null), "Los gestos deben quedar apagados");
            Assert.IsNotNull(Object.FindAnyObjectByType<HoldButton>());
        }

        [UnityTest]
        public IEnumerator ComprarMejorarYProbar()
        {
            Wardrobe w = app.Settings.wardrobe;
            Suit panda = System.Array.Find(w.suits, s => s.id == "panda");
            app.OpenRobots();
            yield return new WaitForSeconds(0.8f);
            var panel = Object.FindAnyObjectByType<WardrobePanel>();

            panel.Pick(panda);
            panel.Buy();
            Assert.IsFalse(Progress.Unlocked(panda), "Sin cristales no se compra");
            Assert.AreEqual("chispa", Progress.Worn(CosmeticKind.Suit), "Probar no es ponerse");

            Progress.Earn(panda.price + w.upgradePrices[0]);
            panel.Buy();
            Assert.AreEqual("panda", Progress.Worn(CosmeticKind.Suit));
            panel.Upgrade();
            Assert.AreEqual(1, Progress.SuitLevel("panda"));
            Assert.AreEqual(0, Progress.Crystals);
            panel.Upgrade();
            Assert.AreEqual(1, Progress.SuitLevel("panda"));

            foreach (CosmeticKind kind in System.Enum.GetValues(typeof(CosmeticKind)))
            {
                panel.ShowTab(kind);
                foreach (Cosmetic item in w.Items(kind)) { panel.Pick(item); yield return null; }
            }
            app.CloseRobots();
            yield return null;
        }

        [Test]
        public void LosArticulosTienenDibujoEIdentificadorPropio()
        {
            Wardrobe w = app.Settings.wardrobe;
            var ids = new HashSet<string>();
            foreach (CosmeticKind kind in System.Enum.GetValues(typeof(CosmeticKind)))
                foreach (Cosmetic item in w.Items(kind))
                {
                    if (item.id != "") Assert.IsTrue(ids.Add(item.id), "Repetido: " + item.id);
                    if (item is Suit s) Assert.IsNotNull(s.pattern, item.name);
                    if (item is Hat h && h.id != "") Assert.IsNotNull(h.model, item.name);
                    if (item is EyeStyle e) Assert.IsTrue(e.open != null && e.happy != null, item.name);
                }
        }
    }
}
