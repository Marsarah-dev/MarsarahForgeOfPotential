
using System;
using System.Collections.Generic;
using MarsarahForgeOfPotential.Managers;

namespace MarsarahForgeOfPotential.Database
{
	internal abstract class EnchantmentDefinition
	{
		public string Id { get; }
		public string DisplayName { get; }
		public BiomeTier MinimumBiome { get; }

		protected EnchantmentDefinition(string id, string displayName, BiomeTier minimumBiome)
		{
			Id = id;
			DisplayName = displayName;
			MinimumBiome = minimumBiome;
		}
	}

	internal sealed class ElementalSpecializationDefinition : EnchantmentDefinition
	{
		public HitData.DamageType Element { get; }

		public float ConversionFraction { get; }
		public float ConversionMultiplier { get; }

		public float ElementalFraction => ConversionFraction * ConversionMultiplier;
		public float BonusFraction => ConversionFraction * (ConversionMultiplier - 1f);

		public ElementalSpecializationDefinition(string id, string displayName, BiomeTier minimumBiome, HitData.DamageType element, float conversionFraction, float conversionMultiplier)
			: base(id, displayName, minimumBiome)
		{
			Element = element;
			ConversionFraction = conversionFraction;
			ConversionMultiplier = conversionMultiplier;
		}
	}

	internal static class EnchantmentDatabase
	{
		private static readonly LogManager log = new LogManager("Enchantment Database", LogManager.LogLevel.Info);


		// Enchantment identifiers
		public const string FireSpecialization = "fire_specialization";


		// Enchantment definitions
		private static readonly Dictionary<string, EnchantmentDefinition> definitions = new Dictionary<string, EnchantmentDefinition>(StringComparer.Ordinal)
		{
			{
				FireSpecialization,
				new ElementalSpecializationDefinition(FireSpecialization, "Fire Specialization", BiomeTier.BlackForest, HitData.DamageType.Fire, 0.20f, 1.30f)
			}
		};


		// Initialization
		public static int Count => definitions.Count;

		public static void Initialize()
		{
			log.Info($"Enchantment database initialized. Registered enchantments: {Count}.");
		}


		// Enchantment lookup
		public static bool TryGet(string enchantmentId, out EnchantmentDefinition definition)
		{
			definition = null;

			if (string.IsNullOrEmpty(enchantmentId))
				return false;

			return definitions.TryGetValue(enchantmentId, out definition);
		}
	}
}
