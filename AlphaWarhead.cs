using Akequ.Base;
using Akequ.Plugins;
using UnityEngine;
using UnityEngine.UI;

namespace AlphaWarheadPlugin
{
    // Точка входа плагина — по образцу твоего OmegaWarhead
    public class PluginInitializator
    {
        private const float COUNTDOWN_SECONDS = 97f;

        private static AudioClip _clipAlpha;
        private static bool _loadedAlpha;

        private static bool _activated;
        private static bool _detonated;
        private static float _timer;

        public static void InitServer()
        {
            PluginAPI.RegisterAdminPanel("Альфа", BuildUI);

            // По аналогии с Update-циклом Omega — тикаем таймер каждый кадр на сервере
            HookManager.OnUpdate(ServerUpdate);
        }

        private static void BuildUI(GameObject adminPanel)
        {
            UIManager.CreateHeader(adminPanel, "Альфа");

            var group = UIManager.CreateHorizontalGroup(adminPanel);

            UIManager.CreateButton(group, "Активировать", (isAdmin, conn) =>
            {
                if (!isAdmin)
                    return;

                ServerActivateAlpha();
            });

            UIManager.CreateButton(group, "Деактивировать", (isAdmin, conn) =>
            {
                if (!isAdmin)
                    return;

                ServerDeactivateAlpha();
            });
        }

        // Активация: двери, красный свет, таймер, объявление всем
        private static void ServerActivateAlpha()
        {
            if (_activated)
                return;

            _activated = true;
            _detonated = false;
            _timer = COUNTDOWN_SECONDS;

            // Открыть и заблокировать все двери — реальные методы найдены в Assembly-CSharp.dll
            // (DoorManager.Instance.doors, BlockDoor)
            foreach (var door in DoorManager.Instance.doors)
            {
                door.BlockDoor();
            }

            // Красный свет по всему комплексу, как при обычной альфа-боеголовке
            LightManager.EnableRedLights(true);

            ClientOnActivated();
        }

        // Деактивация: разблокировать двери, вернуть обычный свет, остановить таймер и музыку у всех
        private static void ServerDeactivateAlpha()
        {
            if (!_activated)
                return;

            _activated = false;
            _detonated = false;
            _timer = 0f;

            foreach (var door in DoorManager.Instance.doors)
            {
                door.UnblockDoor();
                door.CloseDoor();
            }

            LightManager.EnableRedLights(false);

            ScriptHelper.SendToEveryone("AlphaWarheadDeactivated", null);
        }

        // Вызывается на клиенте при получении события "AlphaWarheadDeactivated"
        public static void ClientOnDeactivatedHandler()
        {
            var audioSource = Object.FindObjectOfType<AudioSource>();
            if (audioSource != null)
                audioSource.Stop();
        }

        // Рассылка всем клиентам: объявление Cassie + звук + начало отсчёта на экране
        private static void ClientOnActivated()
        {
            ScriptHelper.SendToEveryone("AlphaWarheadActivated", null);
        }

        // Вызывается на клиенте при получении события "AlphaWarheadActivated"
        public static void ClientOnActivatedHandler()
        {
            ScriptHelper.ClientShowCassie(
                "Внимание. Альфа боеголовка активирована. У всего персонала 97 секунд, чтобы покинуть комплекс.");

            ClientPlayAlphaSound();
        }

        private static void ClientPlayAlphaSound()
        {
            if (!_loadedAlpha)
            {
                // Файл должен быть подключен как Embedded Resource в проекте плагина
                _clipAlpha = ScriptHelper.LoadClip("AlphaWarheadPlugin.Resources.alpha_sound.m4a");
                _loadedAlpha = true;
            }

            var audioSource = Object.FindObjectOfType<AudioSource>();
            if (audioSource == null)
                return;

            audioSource.volume = 1f;
            audioSource.clip = _clipAlpha;
            audioSource.loop = false;
            audioSource.Play();
        }

        // Серверный тик таймера — вызывается каждый кадр (аналог Update в OmegaWarhead)
        private static void ServerUpdate()
        {
            if (!_activated || _detonated)
                return;

            if (!ScriptHelper.GetLocalPlayer().isServer)
                return;

            _timer -= Time.deltaTime;

            if (_timer <= 0f)
            {
                _detonated = true;
                OnDetonationServer();
            }
        }

        // Детонация — аналог OnDetonationServer в Omega
        private static void OnDetonationServer()
        {
            ScriptHelper.SendToEveryone("AlphaWarheadDetonated", null);
            _activated = false;
        }

        // Вызывается на клиенте при получении события "AlphaWarheadDetonated"
        public static void ClientShowEndScreenHandler()
        {
            ScriptHelper.CreateEndScreen(
                "Альфа боеголовка детонировала.\nОбъект комплекса уничтожен.");
        }
    }
}
