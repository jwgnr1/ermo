using System.Collections.Generic;
using UnityEngine;

namespace Ermo
{
    public sealed partial class ShoppingGeometry
    {
        private void BuildArcade()
        {
            var cyan = Neon("arcade-cyan", new Color(.10f, .84f, 1f), 1.5f);
            var magenta = Neon("arcade-magenta", new Color(1f, .16f, .62f), 1.5f);
            Box("Carpete do fliperama", new Vector3(0f, .022f, 36f), new Vector3(21.8f, .035f, 15f), carpet, false);
            foreach (float x in new[] { -9f, -6f, -3f, 0f, 3f, 6f, 9f })
                Box("Grade neon do fliperama", new Vector3(x, .045f, 36f), new Vector3(.05f, .02f, 14.4f),
                    x < 0f ? magenta : cyan, false);
            foreach (float z in new[] { 30f, 34f, 38f, 42f })
                Box("Grade neon do fliperama", new Vector3(0f, .046f, z), new Vector3(21.2f, .02f, .05f), cyan, false);

            var colors = new[]
            {
                new Color(1f, .34f, .52f), new Color(.24f, .66f, 1f), new Color(1f, .78f, .20f),
                new Color(.42f, .90f, .56f), new Color(.86f, .34f, 1f), new Color(1f, .48f, .20f),
                new Color(.28f, .88f, .92f), new Color(1f, .86f, .58f)
            };
            for (int i = 0; i < 8; i++)
                ArcadeCabinet(new Vector3(-7.35f + i * 2.1f, 0f, 44f), 180f, colors[i], i);

            foreach (float x in new[] { -5f, 0f, 5f })
                Pinball(new Vector3(x, 0f, 31.4f), 180f, x < 0f ? magenta : cyan);

            var signBack = Neon("fliperama-back", new Color(.52f, .06f, .42f), .7f);
            Box("Fundo do letreiro do fliperama", new Vector3(0f, 3.15f, 45.62f), new Vector3(12.4f, 1.25f, .12f), signBack, false);
            var sign = FlickerNeon("fliperama", new Color(1f, .22f, .66f), 2.8f, 1.2f, 0);
            Box("Moldura do fliperama", new Vector3(0f, 3.78f, 45.5f), new Vector3(12.6f, .07f, .08f), sign, false);
            Box("Moldura do fliperama", new Vector3(0f, 2.52f, 45.5f), new Vector3(12.6f, .07f, .08f), sign, false);
            SignCount++;

            Point("Luz rosa do fliperama", new Vector3(-4.5f, 2.7f, 36f), new Color(1f, .28f, .66f), 1.5f, 11f);
            Point("Luz azul do fliperama", new Vector3(4.5f, 2.7f, 36f), new Color(.22f, .64f, 1f), 1.5f, 11f);
            Point("Luz do letreiro do fliperama", new Vector3(0f, 3.2f, 44.4f), new Color(1f, .34f, .62f), 1.3f, 9f);

            foreach (float x in new[] { -7f, 7f })
                Cylinder("Banco do fliperama", root, new Vector3(x, .34f, 35.4f), new Vector3(.52f, .36f, .52f),
                    fabricRed, true);
            foreach (float x in new[] { -6.4f, 6.4f })
                Pole("Pé do banco", root, new Vector3(x, 0f, 35.4f), new Vector3(x, .4f, 35.4f), .06f, chrome);

            for (int i = 0; i < 4; i++)
                NeonBar("Neon do teto do fliperama", root, new Vector3(-9.4f, 4.10f, 30f + i * 4f),
                    new Vector3(9.4f, 4.10f, 30f + i * 4f), .025f, i % 2 == 0 ? magenta : cyan);
        }

        private void ArcadeCabinet(Vector3 position, float yaw, Color color, int index)
        {
            var shell = Group("Fliperama / gabinete", position, yaw);
            Box("Corpo do gabinete", shell, new Vector3(0f, .95f, 0f), new Vector3(.95f, 1.9f, .8f), cabinet);
            Box("Painel lateral", shell, new Vector3(-.49f, .95f, 0f), new Vector3(.04f, 1.5f, .62f),
                Neon("cabinet-side" + index, color, .9f), false);
            Box("Painel lateral", shell, new Vector3(.49f, .95f, 0f), new Vector3(.04f, 1.5f, .62f),
                Neon("cabinet-side" + index, color, .9f), false);
            Box("Tela do fliperama", shell, new Vector3(0f, 1.34f, .405f), new Vector3(.62f, .44f, .04f),
                Neon("cabinet-screen" + index, Color.HSVToRGB((index * .13f) % 1f, .7f, .9f), 1.5f, 1), false);
            Box("Moldura da tela", shell, new Vector3(0f, 1.34f, .39f), new Vector3(.76f, .58f, .05f), black, false);
            Box("Marquise do gabinete", shell, new Vector3(0f, 1.78f, .405f), new Vector3(.86f, .22f, .04f),
                Neon("cabinet-marquee" + index, color, 1.9f, 2), false);
            SignCount++;
            Box("Painel de controle", shell, new Vector3(0f, 1.02f, .48f), new Vector3(.84f, .14f, .28f), black, false);
            Cylinder("Joystick", shell, new Vector3(-.22f, 1.16f, .50f), new Vector3(.07f, .10f, .07f), black, false);
            Sphere("Botão", shell, new Vector3(.10f, 1.12f, .50f), Vector3.one * .13f,
                Paint("arcade-button" + index, color), false);
            Sphere("Botão", shell, new Vector3(.26f, 1.12f, .50f), Vector3.one * .13f,
                Paint("arcade-button2" + index, new Color(1f, .82f, .22f)), false);
            Box("Fenda de moedas", shell, new Vector3(0f, .74f, .41f), new Vector3(.24f, .10f, .02f), brass, false);
            Box("Base do gabinete", shell, new Vector3(0f, .12f, 0f), new Vector3(1.02f, .24f, .86f), darkMetal, false);
        }

        private void Pinball(Vector3 position, float yaw, Material accent)
        {
            var pinball = Group("Pinball", position, yaw);
            foreach (float x in new[] { -.42f, .42f })
                foreach (float z in new[] { -.78f, .78f })
                    Pole("Perna do pinball", pinball, new Vector3(x, 0f, z), new Vector3(x, .78f, z), .04f, chrome);
            var table = Box("Mesa do pinball", pinball, new Vector3(0f, .85f, .05f), new Vector3(1.05f, .14f, 1.85f), cabinet);
            table.transform.localRotation = Quaternion.Euler(-9f, 0f, 0f);
            var playfield = Box("Pista iluminada", pinball, new Vector3(0f, .94f, .10f), new Vector3(.9f, .02f, 1.5f),
                Neon("pinball-field", new Color(1f, .66f, .18f), 1.2f, 1), false);
            playfield.transform.localRotation = Quaternion.Euler(-9f, 0f, 0f);
            Box("Caixa traseira", pinball, new Vector3(0f, 1.55f, -.78f), new Vector3(1.05f, .78f, .26f), cabinet);
            Box("Tela do pinball", pinball, new Vector3(0f, 1.58f, -.64f), new Vector3(.82f, .50f, .03f), accent, false);
            for (int i = 0; i < 4; i++)
                Sphere("Bumper", pinball, new Vector3(-.25f + (i % 2) * .5f, 1.02f, -.25f + (i / 2) * .55f),
                    Vector3.one * .10f, accent, false);
        }

        private void BuildFoodCourt()
        {
            float y = ShoppingLayout.UpperY;
            Box("Piso da praça de alimentação", new Vector3(0f, y + .035f, 37f), new Vector3(19.5f, .04f, 15.5f),
                checker, false);
            var trim = Neon("food-trim", new Color(1f, .80f, .26f), 1.7f);
            Box("Borda da praça de alimentação", new Vector3(0f, y + .06f, 29.4f), new Vector3(19.0f, .02f, .10f), trim, false);

            float[] counterX = { -6.6f, 0f, 6.6f };
            string[] counterNames = { "PIZZA 85", "SORVETE", "CAFÉ" };
            Color[] counterColors =
            {
                new Color(.82f, .16f, .14f), new Color(.16f, .58f, .82f), new Color(.82f, .58f, .16f)
            };
            for (int i = 0; i < 3; i++) FoodCounter(counterX[i], y, 44.2f, counterNames[i], counterColors[i]);

            var bigSign = Neon("food-big", new Color(1f, .72f, .18f), 2.2f, 2);
            Box("Painel da praça de alimentação", new Vector3(0f, 7.85f, 45.63f), new Vector3(19f, 1.35f, .12f),
                signBoard, false);
            Box("Moldura da praça", new Vector3(0f, 8.52f, 45.52f), new Vector3(19.2f, .07f, .07f), bigSign, false);
            Box("Moldura da praça", new Vector3(0f, 7.18f, 45.52f), new Vector3(19.2f, .07f, .07f), bigSign, false);
            SignCount++;

            Vector3[] tables =
            {
                new Vector3(-5.2f, y, 32.4f), new Vector3(0f, y, 32.4f), new Vector3(5.2f, y, 32.4f),
                new Vector3(-5.2f, y, 40f), new Vector3(0f, y, 40f), new Vector3(5.2f, y, 40f)
            };
            for (int i = 0; i < tables.Length; i++)
            {
                FoodTable(tables[i], i);
                if (i % 2 == 0) HangingLamp(tables[i] + new Vector3(0f, 0f, 0f));
            }
            TrashBin(new Vector3(-8.6f, y, 43f));
            TrashBin(new Vector3(8.6f, y, 43f));
            foreach (float x in new[] { -8.2f, 8.2f })
                Planter(new Vector3(x, y, 30.8f), .9f);
            Point("Luz quente da praça", new Vector3(0f, 7.2f, 37f), new Color(1f, .82f, .56f), 1.5f, 14f);
            Point("Luz fria da praça", new Vector3(-7f, 7.2f, 40f), new Color(.70f, .86f, 1f), 1.0f, 11f);

            NeonBar("Neon do teto da praça", root, new Vector3(-9.2f, 8.66f, 30f), new Vector3(-9.2f, 8.66f, 44f), .03f,
                Neon("food-ceil-pink", new Color(1f, .30f, .64f), 1.7f));
            NeonBar("Neon do teto da praça", root, new Vector3(9.2f, 8.66f, 30f), new Vector3(9.2f, 8.66f, 44f), .03f,
                Neon("food-ceil-cyan", new Color(.18f, .78f, 1f), 1.7f));
        }

        private void FoodCounter(float x, float floorY, float z, string name, Color color)
        {
            var counter = Group("Balcão / " + name, new Vector3(x, floorY, z), 180f);
            Box("Balcão", counter, new Vector3(0f, .58f, 0f), new Vector3(5.6f, 1.16f, .95f), cream);
            Box("Tampo", counter, new Vector3(0f, 1.18f, 0f), new Vector3(5.75f, .08f, 1.08f), counterTop, false);
            Box("Frontão do balcão", counter, new Vector3(0f, .55f, .51f), new Vector3(5.55f, .70f, .05f),
                Paint("counter-front" + name, color), false);
            Box("Fundo", counter, new Vector3(0f, 1.32f, -.82f), new Vector3(5.7f, 2.6f, .14f), wall);
            Box("Prateleira", counter, new Vector3(0f, 1.95f, -.60f), new Vector3(5.2f, .08f, .35f), wood, false);
            for (int i = 0; i < 7; i++)
                Box("Produto do balcão", counter, new Vector3(-2.2f + i * .73f, 2.12f, -.60f),
                    new Vector3(.38f, .30f, .28f), Paint("food-product" + name + i,
                        Color.HSVToRGB(i * .11f, .55f, .9f)), false);
            Box("Toldo do balcão", counter, new Vector3(0f, 2.62f, -.30f), new Vector3(5.9f, .10f, 1.25f),
                Paint("food-awning" + name, color), false);
            var neon = Neon("food-neon" + name, color, 2.0f, 1);
            Box("Neon do balcão", counter, new Vector3(0f, 2.53f, -.92f), new Vector3(5.5f, .05f, .04f), neon, false);
            SignCount++;
            Point("Luz do balcão", new Vector3(x, floorY + 2.4f, z - .4f), new Color(1f, .84f, .62f), .9f, 7f);
        }

        private void FoodTable(Vector3 position, int index)
        {
            var table = Group("Mesa da praça", position);
            Cylinder("Tampo da mesa", table, new Vector3(0f, .78f, 0f), new Vector3(1.55f, .05f, 1.55f),
                checker, true);
            Pole("Haste da mesa", table, Vector3.zero, Vector3.up * .77f, .06f, chrome);
            Cylinder("Base da mesa", table, new Vector3(0f, .02f, 0f), new Vector3(.75f, .02f, .75f), chrome, true);
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f + index * .4f;
                Vector3 p = new Vector3(Mathf.Sin(a) * 1.15f, 0f, Mathf.Cos(a) * 1.15f);
                Cylinder("Banco", table, p + Vector3.up * .47f, new Vector3(.44f, .05f, .44f), fabricRed, true);
                Pole("Pé do banco", table, p, p + Vector3.up * .45f, .045f, chrome);
            }
            Box("Bandeja", table, new Vector3(.2f, .84f, .1f), new Vector3(.52f, .03f, .36f),
                Paint("tray" + index, new Color(.56f, .12f, .14f)), false);
            Cylinder("Copo", table, new Vector3(-.25f, .93f, -.12f), new Vector3(.09f, .075f, .09f),
                Paint("cup" + index, new Color(.86f, .88f, .82f)), false);
        }

        private void HangingLamp(Vector3 table)
        {
            float ceiling = 8.9f;
            Pole("Cabo da luminária", root, new Vector3(table.x, ceiling, table.z),
                new Vector3(table.x, 6.5f, table.z), .012f, metal);
            Cylinder("Cúpula da luminária", root, new Vector3(table.x, 6.4f, table.z),
                new Vector3(1.05f, .12f, 1.05f), Paint("lamp-shade", new Color(.78f, .28f, .16f)), false);
            Cylinder("Lâmpada da praça", root, new Vector3(table.x, 6.28f, table.z),
                new Vector3(.5f, .04f, .5f), lamp, false);
            Point("Luz da mesa", new Vector3(table.x, 6.1f, table.z), new Color(1f, .82f, .58f), 1.1f, 8f);
        }

        private void BuildCeilingLights()
        {
            foreach (float z in new[] { -36f, -24f, -10f, 10f, 24f, 36f })
            {
                Pole("Cabo da luminária central", root, new Vector3(0f, 8.9f, z), new Vector3(0f, 4.05f, z), .012f, metal);
                Sphere("Globo central", root, new Vector3(0f, 3.75f, z), Vector3.one * .72f, lamp);
                Point("Luz central", new Vector3(0f, 3.55f, z), new Color(1f, .90f, .72f), 1.6f, 19f);
            }
            foreach (float side in new[] { -1f, 1f })
                foreach (float z in new[] { -30f, -10f, 10f, 30f })
                {
                    Point("Luz da galeria inferior", new Vector3(side * 12.4f, 3.86f, z),
                        new Color(1f, .90f, .74f), .95f, 14f);
                    Box("Difusor da galeria", new Vector3(side * 12.4f, 4.16f, z), new Vector3(3.4f, .05f, .7f),
                        lampCool, false);
                    Point("Luz da galeria superior", new Vector3(side * 12.4f, 8.6f, z),
                        new Color(1f, .92f, .78f), .9f, 13f);
                    Box("Difusor superior", new Vector3(side * 12.4f, 8.86f, z), new Vector3(2.8f, .05f, .65f),
                        lampCool, false);
                }
            Point("Luz da entrada", new Vector3(0f, 3.2f, -39f), new Color(1f, .84f, .62f), 1.3f, 11f);
            Point("Luz do átrio", new Vector3(0f, 5.0f, -4f), new Color(1f, .92f, .80f), 1.4f, 17f);
        }

        private void BuildHangingSigns()
        {
            HangingSign(new Vector3(0f, 4.15f, -29f), 4.22f, new Color(1f, .24f, .42f));
            HangingSign(new Vector3(0f, 4.15f, -8f), 8.9f, new Color(.18f, .76f, 1f));
            HangingSign(new Vector3(0f, 4.15f, 13f), 8.9f, new Color(1f, .76f, .18f));
            HangingSign(new Vector3(0f, 4.15f, 31f), 4.22f, new Color(1f, .30f, .66f));
        }

        private void HangingSign(Vector3 position, float ceilingY, Color accent)
        {
            var group = Group("Placa suspensa", position);
            foreach (float x in new[] { -1.7f, 1.7f })
                Pole("Cabo da placa", group, new Vector3(x, .4f, 0f), new Vector3(x, ceilingY - position.y, 0f),
                    .012f, metal);
            Box("Corpo da placa", group, Vector3.zero, new Vector3(3.9f, .84f, .10f), black);
            var neon = Neon("hanging" + accent, accent, 1.9f);
            Box("Moldura da placa", group, new Vector3(0f, .44f, 0f), new Vector3(3.95f, .05f, .12f), neon, false);
            Box("Moldura da placa", group, new Vector3(0f, -.44f, 0f), new Vector3(3.95f, .05f, .12f), neon, false);
            // Both faces get a dim backlit panel instead of lettering, so the
            // sign still reads as a lit cabinet from either side.
            Box("Painel da placa", group, new Vector3(0f, 0f, .045f), new Vector3(3.5f, .62f, .01f),
                signBoard, false);
            Box("Painel da placa", group, new Vector3(0f, 0f, -.045f), new Vector3(3.5f, .62f, .01f),
                signBoard, false);
            SignCount++;
        }
    }
}
