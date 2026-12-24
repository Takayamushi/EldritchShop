using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop.Shop
{
    /// <summary>Lets the player select and choose a spot in the shop or the bedroom with the mouse, the keyboard or a gamepad.</summary>
    public sealed class ShopSelection : MonoBehaviour
    {
        private const float NavigateThreshold = 0.5f;
        private const float MarkerThickness = 0.08f;
        private const int MarkerOrder = 100;

        private static readonly Color MarkerColor = new Color(1f, 0.8f, 0.4f);

        [SerializeField] private Camera view;

        private readonly Dictionary<ShopSpot, GameObject> markers = new Dictionary<ShopSpot, GameObject>();
        private IReadOnlyList<ShopSpot> spots = Array.Empty<ShopSpot>();
        private InputAction navigate;
        private InputAction point;
        private InputAction select;
        private Vector2 lastPointer;
        private bool isNavigating;

        public event Action<ShopSpot> Selected;

        public event Action<ShopSpot> Chosen;

        /// <summary>The selected spot. Null until the first one is selected.</summary>
        public ShopSpot Current { get; private set; }

        /// <summary>The place of the selected spot in pixels, counted from the top left of the screen.</summary>
        public Rect CurrentOnScreen
        {
            get
            {
                Vector2 min = view.WorldToScreenPoint(Current.Area.min);
                Vector2 max = view.WorldToScreenPoint(Current.Area.max);
                return Rect.MinMaxRect(min.x, Screen.height - max.y, max.x, Screen.height - min.y);
            }
        }

        private void Awake()
        {
            InputActionMap actions = InputSystem.actions.FindActionMap("Shop", true);
            navigate = actions.FindAction("Navigate", true);
            point = actions.FindAction("Point", true);
            select = actions.FindAction("Select", true);
        }

        private void OnEnable()
        {
            navigate.Enable();
            point.Enable();
            select.Enable();

            // A direction that is still held is not meant for the shop.
            isNavigating = true;
            lastPointer = point.ReadValue<Vector2>();
            ShowMarker(true);
        }

        private void OnDisable()
        {
            navigate.Disable();
            point.Disable();
            select.Disable();
            ShowMarker(false);
        }

        /// <summary>Changes what can be selected.</summary>
        public void Use(IReadOnlyList<ShopSpot> newSpots, ShopSpot selected)
        {
            foreach (GameObject marker in markers.Values)
                Destroy(marker);
            markers.Clear();

            spots = newSpots;
            Select(selected);
        }

        public void Select(ShopSpot spot)
        {
            ShowMarker(false);
            Current = spot;
            ShowMarker(enabled);
            Selected?.Invoke(spot);
        }

        /// <param name="direction">Up, down, left or right.</param>
        public void Move(Vector2 direction) => Select(SpotNavigation.Next(spots, Current, direction));

        /// <summary>Does what the selected spot is for.</summary>
        public void Choose() => Chosen?.Invoke(Current);

        private void Update()
        {
            Vector2 direction = navigate.ReadValue<Vector2>();
            bool wasNavigating = isNavigating;
            isNavigating = direction.magnitude > NavigateThreshold;
            if (isNavigating && !wasNavigating)
                Move(MainDirection(direction));

            // A pointer that rests on a spot leaves the selection to the other devices.
            Vector2 pointer = point.ReadValue<Vector2>();
            Vector2 position = view.ScreenToWorldPoint(pointer);
            ShopSpot pointedAt = spots.FirstOrDefault(spot => spot.Contains(position));
            if (pointedAt != null && pointedAt != Current && pointer != lastPointer)
                Select(pointedAt);
            lastPointer = pointer;

            if (!select.WasPressedThisFrame())
                return;

            if (!(select.activeControl?.device is Pointer))
            {
                Choose();
            }
            else if (pointedAt != null)
            {
                if (pointedAt != Current)
                    Select(pointedAt);
                Choose();
            }
        }

        private void ShowMarker(bool isShown)
        {
            if (Current == null)
                return;

            if (!markers.TryGetValue(Current, out GameObject marker))
            {
                if (!isShown)
                    return;
                marker = DrawMarker(Current);
                markers.Add(Current, marker);
            }

            // The markers can go before this object does, when the scene closes.
            if (marker != null)
                marker.SetActive(isShown);
        }

        /// <summary>Draws a frame along the edges of a spot.</summary>
        private GameObject DrawMarker(ShopSpot spot)
        {
            var marker = new GameObject("Selection");
            marker.transform.SetParent(transform, false);

            Vector2[] outer = Grow(spot.Corners, MarkerThickness / 2f);
            Vector2[] inner = Grow(spot.Corners, -MarkerThickness / 2f);
            for (int i = 0; i < outer.Length; i++)
            {
                int next = (i + 1) % outer.Length;
                PlaceholderSprite.CreateQuad("Edge", marker.transform,
                    new[] { outer[i], outer[next], inner[next], inner[i] }, MarkerColor, MarkerOrder);
            }

            return marker;
        }

        /// <summary>Moves the corners apart, or closer together for a negative distance.</summary>
        private static Vector2[] Grow(Vector2[] corners, float distance) => new[]
        {
            corners[0] + new Vector2(-distance, -distance),
            corners[1] + new Vector2(-distance, distance),
            corners[2] + new Vector2(distance, distance),
            corners[3] + new Vector2(distance, -distance)
        };

        private static Vector2 MainDirection(Vector2 direction) => Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
            ? new Vector2(Mathf.Sign(direction.x), 0f)
            : new Vector2(0f, Mathf.Sign(direction.y));
    }
}
