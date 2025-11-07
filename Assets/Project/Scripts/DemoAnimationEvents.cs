using UnityEngine;
using UnityEngine.Events;

namespace Project
{
	[RequireComponent(typeof(Animator))]
	public class DemoAnimationEvents : MonoBehaviour
	{
		public UnityEvent OnRootMotionOn = new();
		public UnityEvent OnRootMotionOff = new();

		private Animator _animator;
		private bool _rootMotion;

		private void Awake()
		{
			_animator = GetComponent<Animator>();
		}

		public void RootMotionOn()
		{
			_rootMotion = true;
			OnRootMotionOn.Invoke();
		}

		public void RootMotionOff()
		{
			_rootMotion = false;
			OnRootMotionOff.Invoke();
		}

		private void OnAnimatorMove()
		{
			if (_rootMotion)
				_animator.ApplyBuiltinRootMotion();
		}
	}
}
