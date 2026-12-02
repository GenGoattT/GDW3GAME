using System;
using System.Collections.Generic;
using Project.Audio;
using Project.Combat;
using Project.Player;
using Project.Scoring;
using Project.Tutorial;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Project.UI
{
    // pause menu, opens with escape
    // has the weapons page (videos for each attack), settings and quit
    public class PauseMenu : MonoBehaviour
    {
        private const string SensitivityKey = "Settings.Sensitivity";
        private const string FovKey = "Settings.Fov";
        private const string MasterKey = "Settings.MasterVolume";
        private const string MusicKey = "Settings.MusicVolume";

        // everything shown for one weapon on the weapons page
        [Serializable]
        public class WeaponInfo
        {
            public string name;
            [TextArea(2, 6)] public string description;
            public string leftTitle;
            [TextArea(2, 6)] public string leftText;
            public VideoClip leftClip;
            public string rightTitle;
            [TextArea(2, 6)] public string rightText;
            public VideoClip rightClip;
        }

        [Header("Layout")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button weaponsButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private GameObject weaponsPage;
        [SerializeField] private GameObject settingsPage;
        [SerializeField] private GameObject quitPage;

        [Header("Weapons")]
        [SerializeField] private WeaponInfo[] weapons = new WeaponInfo[0];
        [SerializeField] private Button[] weaponButtons = new Button[0];
        [SerializeField] private TextMeshProUGUI weaponName;
        [SerializeField] private TextMeshProUGUI weaponDescription;
        [SerializeField] private TextMeshProUGUI leftTitle;
        [SerializeField] private TextMeshProUGUI leftText;
        [SerializeField] private TextMeshProUGUI rightTitle;
        [SerializeField] private TextMeshProUGUI rightText;
        [SerializeField] private RawImage leftVideo;
        [SerializeField] private RawImage rightVideo;
        [SerializeField] private TextMeshProUGUI leftMissing;
        [SerializeField] private TextMeshProUGUI rightMissing;
        [SerializeField] private Color selectedColor = new Color(1f, 0.8f, 0.42f, 1f);
        [SerializeField] private Color idleColor = new Color(0.18f, 0.2f, 0.26f, 1f);

        [Header("Settings")]
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private Slider fovSlider;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private TextMeshProUGUI sensitivityValue;
        [SerializeField] private TextMeshProUGUI fovValue;
        [SerializeField] private TextMeshProUGUI masterValue;
        [SerializeField] private TextMeshProUGUI musicValue;

        [Header("Quit")]
        [SerializeField] private Button restartButton;
        [SerializeField] private Button desktopButton;
        [SerializeField] private Button backButton;

        private readonly List<Behaviour> frozen = new List<Behaviour>();
        private VideoPlayer leftPlayer;
        private VideoPlayer rightPlayer;
        private RenderTexture leftTexture;
        private RenderTexture rightTexture;
        private PlayerCamera playerCamera;
        private MusicPlayer music;
        private float timeScaleBefore = 1f;
        private int selected;

        public static bool IsPaused { get; private set; }

        // hook up all the buttons and sliders
        void Awake()
        {
            IsPaused = false;
            playerCamera = GetComponentInParent<PlayerMovement>() != null
                ? GetComponentInParent<PlayerMovement>().GetComponentInChildren<PlayerCamera>(true)
                : FindFirstObjectByType<PlayerCamera>();

            resumeButton.onClick.AddListener(Resume);
            weaponsButton.onClick.AddListener(() => ShowPage(weaponsPage));
            settingsButton.onClick.AddListener(() => ShowPage(settingsPage));
            quitButton.onClick.AddListener(() => ShowPage(quitPage));
            backButton.onClick.AddListener(() => ShowPage(weaponsPage));
            restartButton.onClick.AddListener(Restart);
            desktopButton.onClick.AddListener(QuitGame);

            for (int i = 0; i < weaponButtons.Length; i++)
            {
                int index = i;
                weaponButtons[i].onClick.AddListener(() => ClickWeapon(index));
            }

            leftPlayer = MakePlayer(leftVideo, out leftTexture);
            rightPlayer = MakePlayer(rightVideo, out rightTexture);

            sensitivitySlider.onValueChanged.AddListener(v => { PlayerPrefs.SetFloat(SensitivityKey, v); ApplySettings(); });
            fovSlider.onValueChanged.AddListener(v => { PlayerPrefs.SetFloat(FovKey, v); ApplySettings(); });
            masterSlider.onValueChanged.AddListener(v => { PlayerPrefs.SetFloat(MasterKey, v); ApplySettings(); });
            musicSlider.onValueChanged.AddListener(v => { PlayerPrefs.SetFloat(MusicKey, v); ApplySettings(); });

            panel.SetActive(false);
        }

        // load saved settings and start hidden
        void Start()
        {
            music = FindFirstObjectByType<MusicPlayer>();
            if (playerCamera != null)
            {
                if (!PlayerPrefs.HasKey(SensitivityKey)) PlayerPrefs.SetFloat(SensitivityKey, playerCamera.MouseSensitivity);
                if (!PlayerPrefs.HasKey(FovKey)) PlayerPrefs.SetFloat(FovKey, playerCamera.BaseFov);
            }
            if (!PlayerPrefs.HasKey(MasterKey)) PlayerPrefs.SetFloat(MasterKey, 1f);
            if (!PlayerPrefs.HasKey(MusicKey)) PlayerPrefs.SetFloat(MusicKey, music != null ? music.Volume : 0.12f);

            sensitivitySlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(SensitivityKey));
            fovSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(FovKey));
            masterSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(MasterKey));
            musicSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(MusicKey));
            ApplySettings();
        }

        // dont leave the game paused if this gets destroyed
        void OnDestroy()
        {
            if (IsPaused) SetPaused(false);
            if (leftTexture != null) leftTexture.Release();
            if (rightTexture != null) rightTexture.Release();
        }

        // escape opens/closes the menu, or goes back a page
        void Update()
        {
            if (!Input.GetKeyDown(KeyCode.Escape)) return;

            if (IsPaused)
            {
                if (quitPage.activeSelf || settingsPage.activeSelf) ShowPage(weaponsPage);
                else Resume();
            }
            else if (CanPause())
            {
                SetPaused(true);
            }
        }

        // cant pause during the results screen or when dead
        private bool CanPause()
        {
            if (Time.timeScale <= 0f) return false;
            PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
            if (player == null || !player.enabled) return false;
            Health health = player.GetComponent<Health>();
            return health == null || !health.IsDead;
        }

        public void Resume()
        {
            if (IsPaused) SetPaused(false);
        }

        // show or hide the menu
        private void SetPaused(bool pause)
        {
            IsPaused = pause;
            panel.SetActive(pause);

            if (pause)
            {
                timeScaleBefore = Time.timeScale < 0.5f ? 1f : Time.timeScale;
                Time.timeScale = 0f;
                AudioListener.pause = true;
                Freeze();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                EnsureEventSystem();
                ShowPage(weaponsPage);
                SelectWeapon(selected);
            }
            else
            {
                StopVideos();
                Time.timeScale = timeScaleBefore;
                AudioListener.pause = false;
                Unfreeze();
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        // stop time, sound and player input and free the mouse
        private void Freeze()
        {
            frozen.Clear();
            PlayerMovement player = FindFirstObjectByType<PlayerMovement>();
            if (player == null) return;

            List<Behaviour> targets = new List<Behaviour> { player };
            targets.AddRange(player.GetComponentsInChildren<PlayerCamera>());
            targets.AddRange(player.GetComponentsInChildren<WeaponManager>());
            foreach (Behaviour b in targets)
            {
                if (b == null || !b.enabled) continue;
                b.enabled = false;
                frozen.Add(b);
            }
        }

        // put everything back how it was
        private void Unfreeze()
        {
            foreach (Behaviour b in frozen)
            {
                if (b != null) b.enabled = true;
            }
            frozen.Clear();
        }

        // buttons need an event system to be clickable
        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            go.GetComponent<EventSystem>().sendNavigationEvents = false;
        }

        // only show one page at a time
        private void ShowPage(GameObject page)
        {
            weaponsPage.SetActive(page == weaponsPage);
            settingsPage.SetActive(page == settingsPage);
            quitPage.SetActive(page == quitPage);

            Tint(weaponsButton, page == weaponsPage);
            Tint(settingsButton, page == settingsPage);
            Tint(quitButton, page == quitPage);

            if (page == weaponsPage) SelectWeapon(selected);
            else StopVideos();
        }

        // fill in the text and videos for the clicked weapon
        // clicking a weapon also tells the tutorial the player checked it
        private void ClickWeapon(int index)
        {
            SelectWeapon(index);
            ActionFeed.Raise(PlayerAction.ViewWeapon, this);
        }

        private void SelectWeapon(int index)
        {
            if (weapons.Length == 0) return;
            selected = Mathf.Clamp(index, 0, weapons.Length - 1);
            WeaponInfo info = weapons[selected];

            for (int i = 0; i < weaponButtons.Length; i++) Tint(weaponButtons[i], i == selected);

            weaponName.text = info.name;
            weaponDescription.text = info.description;
            leftTitle.text = "LEFT CLICK  -  " + info.leftTitle;
            leftText.text = info.leftText;
            rightTitle.text = "RIGHT CLICK  -  " + info.rightTitle;
            rightText.text = info.rightText;

            if (weaponsPage.activeInHierarchy)
            {
                PlayClip(leftPlayer, leftVideo, leftMissing, info.leftClip);
                PlayClip(rightPlayer, rightVideo, rightMissing, info.rightClip);
            }
        }

        // makes a video player that draws into a RawImage
        private VideoPlayer MakePlayer(RawImage target, out RenderTexture texture)
        {
            texture = new RenderTexture(640, 360, 0) { name = target.name + " Video" };
            texture.Create();
            target.texture = texture;

            VideoPlayer player = target.gameObject.AddComponent<VideoPlayer>();
            player.playOnAwake = false;
            player.isLooping = true;
            player.renderMode = VideoRenderMode.RenderTexture;
            player.targetTexture = texture;
            player.audioOutputMode = VideoAudioOutputMode.None;
            player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
            player.skipOnDrop = true;
            return player;
        }

        // play a clip or show "no video" if there isnt one
        private static void PlayClip(VideoPlayer player, RawImage target, TextMeshProUGUI missing, VideoClip clip)
        {
            player.Stop();
            player.clip = clip;
            bool has = clip != null;
            target.color = has ? Color.white : new Color(0.06f, 0.07f, 0.1f, 1f);
            missing.gameObject.SetActive(!has);
            if (has) player.Play();
        }

        private void StopVideos()
        {
            if (leftPlayer != null) leftPlayer.Stop();
            if (rightPlayer != null) rightPlayer.Stop();
        }

        // apply the slider values and save them
        private void ApplySettings()
        {
            float sensitivity = PlayerPrefs.GetFloat(SensitivityKey, sensitivitySlider.value);
            float fov = PlayerPrefs.GetFloat(FovKey, fovSlider.value);
            float master = PlayerPrefs.GetFloat(MasterKey, 1f);
            float musicVolume = PlayerPrefs.GetFloat(MusicKey, 0.12f);

            if (playerCamera != null)
            {
                playerCamera.MouseSensitivity = sensitivity;
                playerCamera.BaseFov = fov;
            }
            AudioListener.volume = master;
            if (music != null) music.SetVolume(musicVolume);

            sensitivityValue.text = sensitivity.ToString("0.0");
            fovValue.text = Mathf.RoundToInt(fov).ToString();
            masterValue.text = Mathf.RoundToInt(master * 100f) + "%";
            musicValue.text = Mathf.RoundToInt(musicVolume / Mathf.Max(0.0001f, musicSlider.maxValue) * 100f) + "%";
        }

        // highlight the selected weapon button
        private void Tint(Button button, bool on)
        {
            Image image = button.GetComponent<Image>();
            if (image != null) image.color = on ? selectedColor : idleColor;
            TextMeshProUGUI label = button.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.color = on ? Color.black : Color.white;
        }

        // restart the level
        private void Restart()
        {
            SetPaused(false);
            if (LevelRun.Instance != null)
            {
                LevelRun.Instance.Restart();
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
            else SceneManager.LoadScene(scene.name);
        }

        // quit (stops play mode in the editor)
        private void QuitGame()
        {
            SetPaused(false);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
