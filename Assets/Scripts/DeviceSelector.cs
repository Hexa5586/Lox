using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(-100)]
public class DeviceSelector : MonoBehaviour
{
    private const float ClickMovementThreshold = 4f;
    private const float RepeatDelay = 0.5f;
    private const float ContinuousRampDuration = 0.05f;

    public static DeviceSelector Instance { get; private set; }

    private DeviceSelectable selected;
    private Inspectable selectedInfo;
    private Camera selectionCamera;
    private bool pressedEmptySpace;
    private Vector2 pressPosition;

    private bool moveHeld;
    private float moveHoldTime;
    private Vector2 lastMoveInput;
    private bool moveContinuous;
    private bool moveDecelerating;
    private float moveSpeedScale;
    private bool rotateHeld;
    private float rotateHoldTime;
    private float lastRotateInput;
    private bool rotateContinuous;
    private bool rotateDecelerating;
    private float rotateSpeedScale;
    private RatchetLoop50Audio ratchetAudio50;
    private StoneSlabLoop60Audio stoneSlabAudio60;
    private ClickSound100Audio clickAudio;

    public DeviceSelectable Selected => selected;
    public Inspectable SelectedInfo => selectedInfo;

    private void Awake()
    {
        Instance = this;
        selectionCamera = Camera.main;
        ratchetAudio50 = gameObject.AddComponent<RatchetLoop50Audio>();
        stoneSlabAudio60 = gameObject.AddComponent<StoneSlabLoop60Audio>();
        clickAudio = gameObject.AddComponent<ClickSound100Audio>();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            if (clickAudio != null)
            {
                clickAudio.Play();
            }

            Inspectable picked = DevicePicker.Pick(Input.mousePosition, selectionCamera);

            if (picked != null)
            {
                Select(picked);
                pressedEmptySpace = false;
            }
            else
            {
                // Pressing empty space starts a box drag; drop the current device
                // selection as soon as the drag gesture begins.
                Select(null);
                pressedEmptySpace = true;
                pressPosition = Input.mousePosition;
            }
        }

        if (pressedEmptySpace && Input.GetMouseButtonUp(0))
        {
            var moveDelta = new Vector2(Input.mousePosition.x, Input.mousePosition.y) - pressPosition;
            pressedEmptySpace = false;

            if (moveDelta.sqrMagnitude < ClickMovementThreshold * ClickMovementThreshold)
            {
                Select(null);
            }
        }

        if (selected == null)
        {
            return;
        }

        bool emitterAction = false;

        if (selected.CanMove)
        {
            // A/D and W/S describe screen-space directions; the device projects them onto
            // its own sliding axis, so the controls stay relative to the player's view.
            float horizontal = 0f;
            float vertical = 0f;

            if (Input.GetKey(KeyCode.A)) horizontal -= 1f;
            if (Input.GetKey(KeyCode.D)) horizontal += 1f;
            if (Input.GetKey(KeyCode.S)) vertical -= 1f;
            if (Input.GetKey(KeyCode.W)) vertical += 1f;

            var screenInput = new Vector2(horizontal, vertical);

            if (screenInput.sqrMagnitude > 0.001f)
            {
                bool newDirection = !moveHeld
                    || Vector2.Dot(screenInput.normalized, lastMoveInput.normalized) < 0.995f;

                if (newDirection)
                {
                    // A tap uses one full-speed frame step and is unchanged.
                    emitterAction |= selected.MoveAlongWall(screenInput, Time.deltaTime);
                    moveHoldTime = 0f;
                    moveContinuous = false;
                    moveDecelerating = false;
                    moveSpeedScale = 0f;
                }
                else
                {
                    moveHoldTime += Time.deltaTime;

                    if (moveContinuous)
                    {
                        moveSpeedScale = Mathf.MoveTowards(
                            moveSpeedScale,
                            1f,
                            Time.deltaTime / ContinuousRampDuration);
                        emitterAction |= selected.MoveAlongWall(
                            screenInput,
                            Time.deltaTime * moveSpeedScale);
                    }
                    else if (moveHoldTime >= RepeatDelay)
                    {
                        moveContinuous = true;
                        moveSpeedScale = Mathf.MoveTowards(
                            0f,
                            1f,
                            Time.deltaTime / ContinuousRampDuration);
                        emitterAction |= selected.MoveAlongWall(
                            screenInput,
                            Time.deltaTime * moveSpeedScale);
                    }

                    moveDecelerating = false;
                }

                lastMoveInput = screenInput;
                moveHeld = true;
            }
            else
            {
                moveHeld = false;
                moveHoldTime = 0f;

                // Only a long press that already reached continuous movement coasts
                // to a stop; a tap or a short press stops immediately.
                if (moveContinuous || moveDecelerating)
                {
                    moveContinuous = false;
                    moveDecelerating = true;
                    emitterAction |= selected.MoveAlongWall(
                        lastMoveInput,
                        Time.deltaTime * moveSpeedScale);
                    moveSpeedScale = Mathf.MoveTowards(
                        moveSpeedScale,
                        0f,
                        Time.deltaTime / ContinuousRampDuration);

                    if (moveSpeedScale <= 0f)
                    {
                        moveDecelerating = false;
                    }
                }
            }
        }

        if (selected.CanRotate)
        {
            float rotate = 0f;

            if (Input.GetKey(KeyCode.LeftArrow)) rotate += 1f;
            if (Input.GetKey(KeyCode.RightArrow)) rotate -= 1f;

            if (Mathf.Abs(rotate) > 0.001f)
            {
                bool newDirection = !rotateHeld
                    || Mathf.Sign(rotate) != Mathf.Sign(lastRotateInput);

                if (newDirection)
                {
                    emitterAction |= selected.Rotate(rotate * selected.RotateSpeed * Time.deltaTime);
                    rotateHoldTime = 0f;
                    rotateContinuous = false;
                    rotateDecelerating = false;
                    rotateSpeedScale = 0f;
                }
                else
                {
                    rotateHoldTime += Time.deltaTime;

                    if (rotateContinuous)
                    {
                        rotateSpeedScale = Mathf.MoveTowards(
                            rotateSpeedScale,
                            1f,
                            Time.deltaTime / ContinuousRampDuration);
                        emitterAction |= selected.Rotate(
                            rotate * selected.RotateSpeed * rotateSpeedScale * Time.deltaTime);
                    }
                    else if (rotateHoldTime >= RepeatDelay)
                    {
                        rotateContinuous = true;
                        rotateSpeedScale = Mathf.MoveTowards(
                            0f,
                            1f,
                            Time.deltaTime / ContinuousRampDuration);
                        emitterAction |= selected.Rotate(
                            rotate * selected.RotateSpeed * rotateSpeedScale * Time.deltaTime);
                    }

                    rotateDecelerating = false;
                }

                lastRotateInput = rotate;
                rotateHeld = true;
            }
            else
            {
                rotateHeld = false;
                rotateHoldTime = 0f;

                if (rotateContinuous || rotateDecelerating)
                {
                    rotateContinuous = false;
                    rotateDecelerating = true;
                    emitterAction |= selected.Rotate(
                        lastRotateInput * selected.RotateSpeed * rotateSpeedScale * Time.deltaTime);
                    rotateSpeedScale = Mathf.MoveTowards(
                        rotateSpeedScale,
                        0f,
                        Time.deltaTime / ContinuousRampDuration);

                    if (rotateSpeedScale <= 0f)
                    {
                        rotateDecelerating = false;
                    }
                }
            }
        }

        if (ratchetAudio50 != null)
        {
            bool isEmitter = selected.GetComponent<LaserEmitter>() != null;
            ratchetAudio50.SetActive(isEmitter && emitterAction);
        }

        if (stoneSlabAudio60 != null)
        {
            stoneSlabAudio60.SetActive(UsesStoneSlabAudio(selected) && emitterAction);
        }
    }

    private static bool UsesStoneSlabAudio(DeviceSelectable device)
    {
        return device.GetComponent<LaserLens>() != null
            || device.GetComponent<LaserPrism>() != null
            || device.GetComponent<LaserMirror>() != null
            || device.GetComponent<LaserConcaveMirror>() != null
            || device.GetComponent<LaserFilter>() != null;
    }

    private void Select(Inspectable info)
    {
        if (selectedInfo == info)
        {
            return;
        }

        if (selected != null)
        {
            selected.SetSelected(false);
        }

        moveHeld = false;
        moveHoldTime = 0f;
        moveContinuous = false;
        moveDecelerating = false;
        moveSpeedScale = 0f;
        rotateHeld = false;
        rotateHoldTime = 0f;
        rotateContinuous = false;
        rotateDecelerating = false;
        rotateSpeedScale = 0f;
        selectedInfo = info;
        selected = info != null ? info.GetComponent<DeviceSelectable>() : null;

        if (ratchetAudio50 != null)
        {
            ratchetAudio50.SetActive(false);
        }

        if (stoneSlabAudio60 != null)
        {
            stoneSlabAudio60.SetActive(false);
        }

        if (selected != null)
        {
            selected.SetSelected(true);
        }
    }
}
