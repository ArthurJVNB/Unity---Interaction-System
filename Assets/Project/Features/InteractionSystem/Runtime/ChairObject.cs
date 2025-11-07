using CFD;
using UnityEngine;
using UnityEngine.Events;

namespace Project.InteractionSystem
{
	public class ChairObject : MonoBehaviour, IInteractable
	{
		[SerializeField] private InteractionPoint _interactionPoint;
		[SerializeField] private InteractionPoint _sitPoint;
		[SerializeField] private AAnimationData _sitAnimation;
		[SerializeField] private AAnimationData _getUpAnimation;
		[SerializeField] private bool _canInteract = true;
		[field: SerializeField] public UnityEvent OnInteract { get; }

		[SerializeField, Space] private GameObject _owner;

		public bool IsInteractionEnabled { get => _canInteract; set => _canInteract = value; }
		public GameObject InteractableGameObject => gameObject;

		private void Reset()
		{
			_interactionPoint = GetComponentInChildren<InteractionPoint>();
		}

		#region IInteractable methods
		public bool CanInteract(GameObject whoWantsToInteract, Vector3 position, Quaternion rotation)
		{
			return IsInteractionEnabled
				//&& _interactionPoint.CanInteract(position, rotation);
				&& (_owner == whoWantsToInteract || _interactionPoint.CanInteract(position, rotation));
				//&& Vector3.Distance(GetNearestInteractionPositionAndRotation(whoWantsToInteract.transform).position.Value, whoWantsToInteract.transform.position) < 1;
		}

		public Vector3? GetNearestInteractionPosition(Vector3 position)
		{
			return _interactionPoint.Position;
		}

		public (Vector3? position, Quaternion? rotation) GetNearestInteractionPositionAndRotation(Vector3 position, Quaternion rotation)
		{
			if (!IsInteractionEnabled) return (null, null);
			var posAndRot = _interactionPoint;
			return (posAndRot.Position, posAndRot.Rotation);
		}

		public bool Interact(GameObject whoIsInteracting, Vector3 position, Quaternion rotation, out InteractionSettings? interactionSettings)
		{
			interactionSettings = null;
			if (!CanInteract(whoIsInteracting, position, rotation))
				return false;

			Debug.Log($"'{name}' interact");
			bool shouldLock = !_owner;
			_owner = shouldLock ? whoIsInteracting : null;
			interactionSettings = new()
			{
				Lock = shouldLock,
				Point = shouldLock ? _sitPoint : _interactionPoint,
				AnimationData = shouldLock ? _sitAnimation : _getUpAnimation
			};
			return true;
		}
		#endregion
	}
}
