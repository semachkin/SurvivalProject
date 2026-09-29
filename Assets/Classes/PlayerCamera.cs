using System;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;
using UnityTemplateProjects;

#nullable enable annotations

public class PlayerCamera : MonoBehaviour 
{
    Transform cameraPoint;

	public static Camera cameraComponent;
	public static PlayerCamera Instance;

	Vector3 cameraDirection;

	float FieldOfView;

	[HideInInspector]
	public float Zoom;

	[HideInInspector]
	public GlobalConfig.CameraConfig cameraConfig;

	public static GlobalConfig.CameraConfig CameraConfig => PlayerCamera.Instance.cameraConfig;

    public static bool cameraMode = true;

	public Character.CharacterSerialized playerCharacterSerialized;

	public Image waterPanel;

	CameraOffset cameraOffset = new();

	public static Character? playerCharacter;

    SimpleCameraController simpleCamera;

    public KeyCode[] SwitchKeys;
	public KeyCode[] TeleportKeys;

#if DEBUG_MODE
	KeyBind SwitchKeybind;
    KeyBind TeleportKeybind;

    [System.Serializable]
    public class KeyBind 
	{
        public KeyCode[] keys;
        public Action action;

        float activateTime = 0;

        public void CheckKeybind() {
            bool status = true;
            foreach (KeyCode key in keys) 
			{
                if (!Input.GetKey(key)) 
				{
                    status = false;
                    break;
                }
            }
            if (status && (Time.time - activateTime) > 0.5f) 
			{
                activateTime = Time.time;
                action();
            }
        }

        public KeyBind(KeyCode[] keys, Action action) 
		{
            this.keys = keys;
            this.action = action;
        }
    }
#endif

	public enum CameraMode
	{
		FirstFace,
		ThirdFace
	};

    public class CameraOffset
	{
		public float Theta
		{
			get => this.theta;
			set 
            {
				theta = value % (Mathf.PI * 2);
			}
		}

		public float Phi
		{
			get => this.phi;
			set
			{
				phi = Mathf.Clamp(value, 0.1f, Mathf.PI - 0.1f);
			}
		}

		public float Radius
		{
			get
			{
				if (Mode == PlayerCamera.CameraMode.ThirdFace)
				{
					float minRadius = PlayerCamera.CameraConfig.constConfig.minRadius;
				
					if (minRadius > MaxRadius)
						minRadius = MaxRadius;

					return Mathf.Clamp(radius, minRadius, MaxRadius);
				}
				else
					return 1;
			}
		}

		public PlayerCamera.CameraMode Mode;

		public Vector3 toVector3()
		{
			return new Vector3(Mathf.Sin(Phi) * Mathf.Cos(Theta), Mathf.Cos(Phi), Mathf.Sin(Phi) * Mathf.Sin(Theta));
		}

		public override string ToString()
		{
			Vector3 vec = this.toVector3();
			return string.Format("({0}, {1}, {2})", vec.x, vec.y, vec.z);
		}

		float theta;
		float phi;

		public float radius;

		public float MaxRadius;

		public CameraOffset()
		{
			Phi = Mathf.PI/2;
			Theta = 0;
			Mode = PlayerCamera.CameraMode.FirstFace;
		}
	}

    public void SetPlayerCharacter(Character character)
	{
		if (character != null)
			cameraPoint = character.transform.Find("CameraPoint");

		character.isPlayer = true;
	
		PlayerCamera.playerCharacter = character;

		GameInterface.curInterface.ConnectInventory(character.inventory);
	}

	public static void TeleportToSpawn()
	{
		PlayerCamera.playerCharacter.Teleport(MapGenerator.currentMap.playerSpawn);
	}

    void OnEnable()
	{
        simpleCamera = GetComponent<SimpleCameraController>();
        simpleCamera.enabled = !cameraMode;
	}

    public void SwitchCameraMode() 
	{
        simpleCamera.enabled = cameraMode;
        cameraMode = !cameraMode;
    }

	void TeleportToCamera() 
	{
		PlayerCamera.playerCharacter.Teleport(transform.position);
	}

	void UpdateUnderwater()
	{
		bool underwater = transform.position.y <= 0;
        float targetAlpha = underwater ? 0.8f : 0f;

		Color waterColor = this.waterPanel.color;

		waterColor.a = Mathf.MoveTowards(
			waterColor.a, 
			underwater ? 0.85f : 0f, 
			Time.deltaTime * (underwater ? 10 : 1)
		);
		
		this.waterPanel.color = waterColor;
	}

	void SetCharacterVisible(bool status)
	{
		if (status)
			PlayerCamera.playerCharacter.characterComponents.InvisibleParts &= ~Character.CharacterComponents.Parts.All;
		else
			PlayerCamera.playerCharacter.characterComponents.InvisibleParts |= Character.CharacterComponents.Parts.All;
	}

	void Awake()
	{
		cameraConfig = ResourcesManager.Instance.globalConfig.cameraConfig;

		PlayerCamera.Instance = this;

		PlayerCamera.cameraComponent = GetComponent<Camera>();
		PlayerCamera.cameraComponent.depthTextureMode |= DepthTextureMode.Depth;

		FieldOfView = PlayerCamera.cameraComponent.fieldOfView;

		cameraOffset.MaxRadius = cameraConfig.constConfig.maxRadius;

#if DEBUG_MODE
        SwitchKeybind = new KeyBind(SwitchKeys, SwitchCameraMode);
		TeleportKeybind = new KeyBind(TeleportKeys, TeleportToCamera);
#endif
	}

	void Start()
	{
		Character player = Character.CreateCharacter(playerCharacterSerialized);

		if (player == null)
			SwitchCameraMode();
		else
			SetPlayerCharacter(player);
	}

    float shakeCounter = 0;

    private void Update()
	{

#if DEBUG_MODE
        SwitchKeybind.CheckKeybind();
		TeleportKeybind.CheckKeybind();
#endif

		if (PlayerCamera.playerCharacter == null) return;

		if (cameraMode)
		{
			bool nPause = !EscapeMenu.gamePaused;
			bool nInterfaceHover = !GameInterface.curInterface.hoverBuffer.active;
			bool nMenuVisible = !GameInterface.Menu.Visible;
			bool nAltKey = !Input.GetKey(KeyCode.LeftAlt);

			if (nPause && nInterfaceHover && nAltKey && nMenuVisible)
			{
				Cursor.lockState = CursorLockMode.Locked;

				float mouseDeltaX = Input.GetAxis("Mouse X");
				float mouseDeltaY = Input.GetAxis("Mouse Y");
				float mouseInverse = cameraConfig.mouseInverse ? -1f : 1f;

				cameraOffset.Theta = cameraOffset.Theta - mouseDeltaX * cameraConfig.mouseSensitivity * mouseInverse;
				cameraOffset.Phi = cameraOffset.Phi + mouseDeltaY * cameraConfig.mouseSensitivity * mouseInverse;

				if (cameraOffset.Mode == CameraMode.ThirdFace)
				{
					float wheelDelta = Input.mouseScrollDelta.y;

					if (Input.GetKey(KeyCode.DownArrow))
						wheelDelta = 1;
					else if (Input.GetKey(KeyCode.UpArrow))
						wheelDelta = -1;

					cameraOffset.radius += wheelDelta * 0.1f;
				}
			}

			if (!nAltKey || !nMenuVisible)
			{
				Cursor.lockState = CursorLockMode.None;
			}

			float horizontal = Input.GetAxis("Horizontal");
			float vertical = Input.GetAxis("Vertical");

			cameraDirection = -cameraOffset.toVector3();

			float characterSpeed = PlayerCamera.playerCharacter.stats.speed;
            
			Vector3 verticalForce = new Vector3(cameraDirection.x, 0f, cameraDirection.z).normalized * vertical;
			Vector3 horizontalForce = new Vector3(cameraDirection.z, 0f, -cameraDirection.x).normalized * horizontal;
			Vector3 direction = (verticalForce + horizontalForce).normalized;

			bool walking = direction.magnitude > 0.01f;
			bool running = Input.GetKey(GameInterface.controls.run);

			bool jumping = Input.GetKey(GameInterface.controls.jump);

			PlayerCamera.playerCharacter.characterState.RunRequest = running;
			
			PlayerCamera.playerCharacter.characterState.JumpRequest = jumping;

			if (running && walking)
			{
				characterSpeed *= 2;

				Zoom = Mathf.MoveTowards(Zoom, cameraConfig.constConfig.runZoom, Time.deltaTime * cameraConfig.constConfig.zoomSpeed);
			}
			else
			{
				Zoom = Mathf.MoveTowards(Zoom, 0, Time.deltaTime * cameraConfig.constConfig.zoomSpeed);
			}

			PlayerCamera.cameraComponent.fieldOfView = FieldOfView * (1 - Zoom);

			float shakeDelta = Time.deltaTime * cameraConfig.constConfig.shakeSpeed * characterSpeed;

            if (cameraConfig.cameraShake && walking) 
            {
				float factor = vertical != 0 ? vertical : horizontal;
                shakeCounter = (shakeCounter + shakeDelta * factor) % (Mathf.PI * 2);
            }
            else
           	{
                float target = Mathf.Round(shakeCounter/Mathf.PI) * Mathf.PI;
				shakeCounter = Mathf.MoveTowards(shakeCounter, target, shakeDelta);
            }

			Quaternion lookRotation = Quaternion.LookRotation(cameraDirection, Vector3.up);

			float shakeForce = cameraConfig.constConfig.shakeForce;

            Vector3 shakeOffset = 
				(1 - Mathf.Abs(Mathf.Sin(shakeCounter + Mathf.PI * 0.5f))) * shakeForce * (lookRotation * Vector3.up) + 
				Mathf.Cos(shakeCounter + Mathf.PI * 0.5f) * shakeForce * (lookRotation * Vector3.right) * cameraConfig.constConfig.shakeSideFactor;

			if (cameraOffset.Mode == CameraMode.FirstFace)
			{
				transform.position = cameraPoint.position;
			}
			else
			{
				Vector3 cameraOrigin = cameraPoint.position + (lookRotation * cameraConfig.constConfig.thirdCameraOffset);
				bool raycastResult = Physics.Raycast(new Ray(cameraOrigin, -cameraDirection), out RaycastHit hit, cameraConfig.constConfig.maxRadius);

				cameraOffset.MaxRadius = raycastResult ? hit.distance : cameraConfig.constConfig.maxRadius;

				transform.position = cameraOrigin + cameraOffset.toVector3() * cameraOffset.Radius;
			}

			transform.rotation = lookRotation;

			if (nMenuVisible)
			{
				transform.position += shakeOffset;
				PlayerCamera.playerCharacter.MoveDirection = direction;
			}
			else
			{
				PlayerCamera.playerCharacter.MoveDirection = Vector3.zero;
			}

			if (Input.GetKeyDown(GameInterface.controls.changeCameraMode))
			{
				cameraOffset.Mode = cameraOffset.Mode == CameraMode.FirstFace ? CameraMode.ThirdFace : CameraMode.FirstFace;
			}

			for (int i = 1; i < 10; i++)
    		{
        		KeyCode key = KeyCode.Alpha0 + i;
        		if (Input.GetKeyDown(key))
        		{
					PlayerCamera.playerCharacter.inventory.EquipTool(i-1);
        		}
			}

			UpdateUnderwater();

			SetCharacterVisible(cameraOffset.Mode == CameraMode.ThirdFace);
		}
		else if (!cameraMode)
		{
			SetCharacterVisible(true);
		}
	}
}