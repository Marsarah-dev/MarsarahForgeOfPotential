
namespace MarsarahForgeOfPotential.Models
{
	internal enum ForgeType
	{
		None,
		Lesser,
		Original
	}

	internal enum ForgeValidationStatus
	{
		InvalidItem,
		Allowed,
		UnsupportedEquipment,
		InvalidForge,
		ForgeNotAllowed,
		InvalidQuality,
		BelowNaturalMaximum,
		AlreadyEnhanced,
		ProgressionLocked,
		NotEnhanced,
		UpgradeOnly,
		InvalidEnchantment,
		EnchantmentNotAllowed,
		AlreadyEnchanted,
		InsufficientIdols
	}

	internal readonly struct ForgeValidationResult
	{
		public ForgeValidationStatus Status { get; }
		public int IdolCost { get; }

		public bool IsAllowed => Status == ForgeValidationStatus.Allowed;

		public ForgeValidationResult(ForgeValidationStatus status, int idolCost = 0)
		{
			Status = status;
			IdolCost = idolCost;
		}
	}
}
