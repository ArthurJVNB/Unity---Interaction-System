using System.Collections;
using Project.InteractionSystem;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace Project
{
	public class PlayerControllerRTS : MonoBehaviour
	{
		[SerializeField] private Camera _camera;
		[SerializeField] private NavMeshAgent _agent;
		[SerializeField] private LayerMask _layerMask = 1 << 0; // Default
		[SerializeField] private InputActionReference _inputMove;
		[SerializeField] private InputActionReference _inputInteract;
		[SerializeField] private Transform _interactionPosition;
		[SerializeField] private Animator _animator;
		[Space]
		[SerializeField] private UnityEvent _onInteractionSuccess;
		[SerializeField] private UnityEvent _onInteractionFailure;
		[SerializeField] private UnityEvent _onInteractionLock;
		[SerializeField] private UnityEvent _onInteractionUnlock;
		[SerializeField] private UnityEvent _onRootMotionEnabled;
		[SerializeField] private UnityEvent _onRootMotionDisabled;

		private RaycastHit _hit;
		private Coroutine _interactWhenPossibleRoutine;
		private bool _isLocked;
		private bool _isRootMotionEnabled;
		private IInteractable _lockedInteractable;

		private Transform InteractionPosition
		{
			get
			{
				if (!_interactionPosition)
					_interactionPosition = transform;
				return _interactionPosition;
			}
		}

		private bool IsLocked
		{
			get => _isLocked;
			set
			{
				if (_isLocked == value) return;
				_isLocked = value;
				if (_isLocked) _onInteractionLock?.Invoke();
				else _onInteractionUnlock?.Invoke();
			}
		}

		private bool IsRootMotionEnabled
		{
			get => _isRootMotionEnabled;
			set
			{
				if (_isRootMotionEnabled == value) return;
				_isRootMotionEnabled = value;
				if (_isRootMotionEnabled) _onRootMotionEnabled?.Invoke();
				else _onRootMotionDisabled?.Invoke();
			}
		}

		private void Awake()
		{
			if (!_camera)
				_camera = Camera.main;

			if (!_interactionPosition)
				_interactionPosition = transform;
		}

		private void OnEnable()
		{
			_inputMove.action.performed += InputMove_performed;
			_inputInteract.action.performed += InputInteract_performed;
		}

		private void OnDisable()
		{
			_inputMove.action.performed -= InputMove_performed;
			_inputInteract.action.performed -= InputInteract_performed;
		}

		private void InputInteract_performed(InputAction.CallbackContext context)
		{
			var value = context.ReadValue<Vector2>();
			Interact(value);
		}

		private void InputMove_performed(InputAction.CallbackContext context)
		{
			var value = context.ReadValue<Vector2>();
			Move(value);
		}

		private void Interact(Vector2 screenPoint)
		{
			Interact(_camera.ScreenPointToRay(screenPoint));
		}

		private void Interact(Ray ray)
		{
			if (_interactWhenPossibleRoutine != null)
			{
				StopCoroutine(_interactWhenPossibleRoutine);
				_interactWhenPossibleRoutine = null;
			}

			if (!Physics.Raycast(ray, out _hit, float.MaxValue, _layerMask)) return;

			if (!_hit.transform.TryGetComponent(out IInteractable interactable)) return;

			if (_lockedInteractable != null)
			{
				if (CanInteract(_lockedInteractable, out Transform toInteract))
				{
					bool interacted = _lockedInteractable.Interact(gameObject, toInteract.position, toInteract.rotation, out var settings);
					CallbacksInteraction(interacted, _lockedInteractable, settings);
					_lockedInteractable = null;
				}
				return;
			}

			_agent.ResetPath(); // Stop any previous movement

			bool canInteract = CanInteract(interactable, out Transform whoCanInteract);
			if (!canInteract)
			{
				Vector3? position = interactable.GetNearestInteractionPosition(InteractionPosition.position);
				if (position.HasValue)
				{
					Debug.Log($"Moving to interaction position {position.Value}");
					_agent.SetDestination(position.Value);
					_interactWhenPossibleRoutine = StartCoroutine(InteractWhenPossibleRoutine(interactable));
					return;
				}

				Debug.Log("Cannot interact");
				_onInteractionFailure?.Invoke();
				return;
			}

			bool couldInteract = interactable.Interact(gameObject, whoCanInteract.position, whoCanInteract.rotation, out var interactionSettings);
			CallbacksInteraction(couldInteract, interactable, interactionSettings);
		}

		private void CallbacksInteraction(bool couldInteract, IInteractable interactable, InteractionSettings? interactionSettings)
		{
			if (interactionSettings.HasValue)
			{
				IsLocked = interactionSettings.Value.Lock;
				_lockedInteractable = IsLocked ? interactable : null;

				if (interactionSettings.Value.AnimationData)
				{
					Debug.Log($"'{interactable.InteractableGameObject.name}' playing animation data '{interactionSettings.Value.AnimationData}'");
					interactionSettings.Value.AnimationData.Apply(_animator);
				}
				if (interactionSettings.Value.Point)
					SmoothPositionAndRotation(interactionSettings.Value.Point.Position, interactionSettings.Value.Point.Rotation);
			}

			// Interaction Events
			if (couldInteract) _onInteractionSuccess?.Invoke();
			else _onInteractionFailure?.Invoke();
		}

		private void Move(Vector2 screenPoint)
		{
			Move(_camera.ScreenPointToRay(screenPoint));
		}

		private void Move(Ray ray)
		{
			if (IsLocked) return;
			if (!Physics.Raycast(ray, out _hit, float.MaxValue, _layerMask)) return;
			if (_hit.transform.TryGetComponent(out IInteractable _)) return;

			if (_agent.enabled) _agent.SetDestination(_hit.point);
		}

		private IEnumerator InteractWhenPossibleRoutine(IInteractable interactable)
		{
			Transform whoCanInteract;
			while (!CanInteract(interactable, out whoCanInteract))
			{
				// DEBUG
				(Vector3? position, Quaternion? rotation) = interactable.GetNearestInteractionPositionAndRotation(transform.position, transform.rotation);

				Transform reference = transform;
				Vector3 start = reference.position;
				Vector3 end = position ?? reference.position;

				Debug.DrawLine(start, end, Color.yellow, .1f);
				if (rotation.HasValue)
				{
					Debug.DrawLine(
						start,
						rotation.Value * Vector3.forward + start,
						Color.blue, .1f);
					rot = rotation.Value.eulerAngles;
				}
				// -----

				float distance = Vector3.Distance(reference.position, position.Value);
				if (distance <= 1 && rotation.HasValue)
				{
					_agent.updateRotation = false;
					transform.rotation = Quaternion.RotateTowards(transform.rotation, rotation.Value, _agent.angularSpeed * Time.deltaTime);
				}

				yield return null;
			}

			_agent.ResetPath();
			_agent.updateRotation = true;
			_interactWhenPossibleRoutine = null;
			bool couldInteract = interactable.Interact(gameObject, whoCanInteract.position, whoCanInteract.rotation, out var requiredAnimation);
			CallbacksInteraction(couldInteract, interactable, requiredAnimation);
		}

		private Coroutine _smoothRoutine;
		private void SmoothPositionAndRotation(Vector3 position, Quaternion rotation)
		{
			if (_smoothRoutine != null)
				StopCoroutine(_smoothRoutine);
			_smoothRoutine = StartCoroutine(Routine(position, rotation));

			IEnumerator Routine(Vector3 position, Quaternion rotation)
			{
				const float smoothTime = .25f;
				const float slerpTime = 2f;
				const float totalTime = 2 * smoothTime;
				float elapsedTime = 0;
				Vector3 startPos = transform.position;
				Vector3 currentVelocity = Vector3.zero;

				Debug.Log($"starting smooth");
				yield return new WaitForSeconds(1);
				while (elapsedTime < totalTime)
				{
					//transform.SetPositionAndRotation(
					//	position: Vector3.SmoothDamp(transform.position, position, ref currentVelocity, smoothTime * Time.deltaTime),
					//	rotation: Quaternion.Slerp(transform.rotation, rotation, smoothTime * Time.deltaTime));

					//transform.position = Vector3.Lerp(startPos, position, elapsedTime / smoothTime);
					//transform.position = Vector3.Lerp(transform.position, position, elapsedTime / smoothTime);
					transform.position = Vector3.SmoothDamp(transform.position, position, ref currentVelocity, smoothTime);

					//transform.rotation = Quaternion.Slerp(transform.rotation, rotation, elapsedTime / slerpTime);

					elapsedTime += Time.deltaTime;
					//Debug.Log($"smooth {remainingTime}");
					yield return null;
				}

				transform.SetPositionAndRotation(position, rotation);
				Debug.Log($"ending smooth");
			}
		}

		private bool CanInteract(IInteractable interactable, out Transform whoCanInteract)
		{
			if (interactable.CanInteract(gameObject, transform.position, transform.rotation))
			{
				whoCanInteract = transform;
				return true;
			}

			if (interactable.CanInteract(gameObject, InteractionPosition.position, InteractionPosition.rotation))
			{
				whoCanInteract = InteractionPosition;
				return true;
			}

			whoCanInteract = null;
			return false;
		}

		private void OnAnimatorMove()
		{
			if (!IsRootMotionEnabled) return;
			_animator.ApplyBuiltinRootMotion();
		}

		public Vector3 dir;
		public Vector3 rot;
		private void OnDrawGizmos()
		{
			Quaternion rot = Quaternion.Euler(this.rot);
			Gizmos.DrawLine(transform.position, transform.position + transform.forward);
			Gizmos.DrawLine(transform.position, transform.position + rot * dir);
		}
	}
}
