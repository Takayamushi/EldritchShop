using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EldritchShop.Shop
{
    /// <summary>Lets the player select and choose a spot in the shop with the mouse, the keyboard or a gamepad.</summary>
    public sealed class ShopSelection : MonoBehaviour
    {
        private const float NavigateThreshold = 0.5f;
        private const float MarkerBorder = 0.1f;

        private static readonly Color MarkerColor = new Color(1f, 0.8f, 0.4f);

        [SerializeField] private ShopView shop;
        [SerializeField] private Camera view;

        private SpriteRenderer marker;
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

            marker = PlaceholderSprite.Create("Selection", transform, Vector2.zero, Vector2.one, MarkerColor, 0);
            marker.enabled = false;
        }

        private void OnEnable()
        {
            navigate.Enable();
            point.Enable();
            select.Enable();

            // A direction that is still held is not meant for the shop.
            isNavigating = true;
            lastPointer = point.ReadValue<Vector2>();
            marker.enabled = Current != null;
        }

        private void OnDisable()
        {
            navigate.Disable();
            point.Disable();
            select.Disable();
            if (marker != null)
                marker.enabled = false;
        }

        public void Select(ShopSpot spot)
        {
            Current = spot;
            marker.enabled = enabled;
            marker.transform.position = spot.Area.center;
            marker.transform.localScale = (Vector3)(spot.Area.size + 2f * MarkerBorder * Vector2.one) + Vector3.forward;
            marker.sortingOrder = spot.SortingOrder - 1;
            Selected?.Invoke(spot);
        }

        /// <param name="direction">Up, down, left or right.</param>
        public void Move(Vector2 direction) => Select(SpotNavigation.Next(shop.Spots, Current, direction));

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
            ShopSpot pointedAt = shop.SpotAt(view.ScreenToWorldPoint(pointer));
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

        private static Vector2 MainDirection(Vector2 direction) => Mathf.Abs(direction.x) > Mathf.Abs(direction.y)
            ? new Vector2(Mathf.Sign(direction.x), 0f)
            : new Vector2(0f, Mathf.Sign(direction.y));
    }
}
