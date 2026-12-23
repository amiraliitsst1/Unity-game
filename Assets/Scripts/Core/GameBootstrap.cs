using UnityEngine;
using IranHighway.Cameras;
using IranHighway.Gameplay;
using IranHighway.PlayerInput;
using IranHighway.Traffic;
using IranHighway.UI;
using IranHighway.Vehicle;
using IranHighway.World;

namespace IranHighway.Core
{
    public enum GameState { Menu, Driving, Paused }

    /// <summary>
    /// Entry point. The scene only needs this one component: it creates the world, the Dena Plus,
    /// traffic, camera and every UI element at runtime.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        public static GameBootstrap Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Menu;
        public GameSettings Settings { get; private set; }
        public PlayerVehicle Car => _car;
        public TrafficManager Traffic => _traffic;
        public NearMissSystem Scoring => _scoring;
        public DriveCamera DriveCamera => _driveCamera;

        InputRouter _input;
        PlayerVehicle _car;
        RoadSystem _road;
        EnvironmentSetup _environment;
        TrafficManager _traffic;
        NearMissSystem _scoring;
        DriveCamera _driveCamera;
        Hud _hud;
        MainMenu _menu;
        PauseMenu _pauseMenu;
        bool _recordShownOnce;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            Settings = GameSettings.CreateDefault();
            MaterialLibrary.Initialize();
            UIFactory.EnsureEventSystem();

            BuildWorld();
            BuildInterface();
            EnterMenu();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void BuildWorld()
        {
            var inputGo = new GameObject("InputRouter");
            inputGo.transform.SetParent(transform, false);
            _input = inputGo.AddComponent<InputRouter>();
            _input.OnCameraSwitch += OnCameraSwitch;
            _input.OnPausePressed += OnPausePressed;

            var camGo = new GameObject("MainCamera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(transform, false);
            _driveCamera = camGo.AddComponent<DriveCamera>();

            var carGo = new GameObject("DenaPlus");
            carGo.transform.SetParent(transform, false);
            _car = carGo.AddComponent<PlayerVehicle>();
            _car.Initialize(_input);
            _car.Crashed += OnCarCrashed;
            _driveCamera.Initialize(_car, Settings.CameraShake);

            var roadGo = new GameObject("RoadSystem");
            roadGo.transform.SetParent(transform, false);
            _road = roadGo.AddComponent<RoadSystem>();
            _road.Initialize(_car.transform, Settings.Quality, -RoadLayout.SegmentLength);

            var envGo = new GameObject("Environment");
            envGo.transform.SetParent(transform, false);
            _environment = envGo.AddComponent<EnvironmentSetup>();
            _environment.Initialize(_car.transform, Settings.Quality);

            var trafficGo = new GameObject("TrafficManager");
            trafficGo.transform.SetParent(transform, false);
            _traffic = trafficGo.AddComponent<TrafficManager>();
            _traffic.Initialize(_car.transform, _car, Settings);

            var scoringGo = new GameObject("NearMissSystem");
            scoringGo.transform.SetParent(transform, false);
            _scoring = scoringGo.AddComponent<NearMissSystem>();
            _scoring.Initialize(_traffic, _car);
            _scoring.OnNearMiss += OnNearMiss;
            _scoring.OnChainBroken += OnChainBroken;
            _scoring.OnNewBest += OnNewBest;
        }

        void BuildInterface()
        {
            var canvas = UIFactory.CreateCanvas(transform, "GameCanvas", 0);
            _hud = canvas.gameObject.AddComponent<Hud>();
            _hud.Build(canvas.transform, TogglePause);

            var menuCanvas = UIFactory.CreateCanvas(transform, "MenuCanvas", 10);
            _menu = menuCanvas.gameObject.AddComponent<MainMenu>();
            _menu.Build(menuCanvas.transform, Settings, StartDriving);

            _pauseMenu = menuCanvas.gameObject.AddComponent<PauseMenu>();
            _pauseMenu.Build(menuCanvas.transform, Resume, RestartRun, EnterMenu);
        }

        void Update()
        {
            if (State != GameState.Driving || _car == null) return;

            float dt = Time.deltaTime;

            // collision with traffic
            TrafficCar hit = _traffic != null && !_car.IsInvulnerable
                ? _traffic.FindCollision(_car.transform.position, _car.HalfExtents)
                : null;
            if (hit != null)
            {
                float closing = Mathf.Abs(_car.Velocity.magnitude - hit.SpeedMs);
                float severity = Mathf.Clamp01(closing / 42f);
                hit.WasCounted = true;
                _car.ApplyCollision(hit.T.position, hit.SpeedMs, severity);
            }

            _hud.Tick(_car, _scoring, _driveCamera, dt);
        }

        public void StartDriving(GameSettings settings)
        {
            bool qualityChanged = settings.Quality != Settings.Quality;
            Settings = settings;
            Settings.Save();

            if (qualityChanged)
            {
                _road.Rebuild(settings.Quality);
                _environment.Rebuild(settings.Quality);
            }

            if (_traffic != null) _traffic.Rebuild(settings);

            _recordShownOnce = false;
            _scoring.ResetRun();
            _car.PlaceAt(RoadLayout.LaneCenterX(2), _car.transform.position.z);
            _car.ResetDriveState(0f);
            _car.ControlsEnabled = true;

            _menu.Hide();
            _pauseMenu.Hide();
            _hud.SetVisible(true);
            _hud.Controls.ReleaseAll();
            Time.timeScale = 1f;
            State = GameState.Driving;
        }

        public void EnterMenu()
        {
            Time.timeScale = 1f;
            State = GameState.Menu;
            SaveProgress();
            if (_car != null)
            {
                _car.ControlsEnabled = false;
                _car.ResetDriveState(0f);
            }
            if (_hud != null) _hud.SetVisible(false);
            if (_pauseMenu != null) _pauseMenu.Hide();
            if (_menu != null) _menu.Show();
        }

        public void RestartRun()
        {
            if (_scoring != null) _scoring.ResetRun();
            if (_traffic != null) _traffic.ClearTraffic();
            if (_car != null)
            {
                _car.PlaceAt(RoadLayout.LaneCenterX(2), _car.transform.position.z);
                _car.ResetDriveState(0f);
                _car.ControlsEnabled = true;
            }
            _recordShownOnce = false;
            _pauseMenu.Hide();
            _hud.SetVisible(true);
            Time.timeScale = 1f;
            State = GameState.Driving;
        }

        public void TogglePause()
        {
            if (State == GameState.Driving) Pause();
            else if (State == GameState.Paused) Resume();
        }

        public void Pause()
        {
            if (State != GameState.Driving) return;
            State = GameState.Paused;
            Time.timeScale = 0f;
            if (_car != null)
            {
                _car.ControlsEnabled = false;
                _car.ResetDriveState(_car.SpeedKmh);
            }
            if (_hud != null)
            {
                _hud.Controls.ReleaseAll();
                _hud.SetVisible(false);
            }
            SaveProgress();
            _pauseMenu.Show(_scoring.Score, _scoring.NearMissCount, _scoring.BestScore);
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            State = GameState.Driving;
            Time.timeScale = 1f;
            _pauseMenu.Hide();
            _hud.SetVisible(true);
            if (_car != null) _car.ControlsEnabled = true;
        }

        void SaveProgress()
        {
            if (_scoring == null) return;
            _scoring.CommitBest();
            if (_car != null) SaveData.AddProgress(_scoring.NearMissCount, _car.DistanceMetres / 1000f);
        }

        void OnCameraSwitch()
        {
            if (_driveCamera != null && State != GameState.Menu) _driveCamera.NextMode();
        }

        void OnPausePressed()
        {
            if (State == GameState.Menu) return;
            TogglePause();
        }

        void OnCarCrashed(float severity)
        {
            if (_driveCamera != null) _driveCamera.Shake(0.35f + severity * 0.9f);
            if (_hud != null) _hud.FlashCrash(severity);
            if (_scoring != null) _scoring.BreakChain();
        }

        void OnNearMiss(int points, int chain, float quality)
        {
            if (_hud != null) _hud.ShowNearMiss(points, chain, quality);
        }

        void OnChainBroken(int chain)
        {
            if (_hud != null) _hud.ShowChainBroken(chain);
        }

        void OnNewBest(int best)
        {
            if (_hud == null || _recordShownOnce) return;
            _recordShownOnce = true;
            _hud.ShowNewRecord();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused && State == GameState.Driving) Pause();
        }
    }
}
