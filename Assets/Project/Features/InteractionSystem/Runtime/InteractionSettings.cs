using CFD;

namespace Project.InteractionSystem
{
	[System.Serializable]
	public struct InteractionSettings
	{
		public bool Lock;
		public InteractionPoint Point;
		public AAnimationData AnimationData;
	}
}
