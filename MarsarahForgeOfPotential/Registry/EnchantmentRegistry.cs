
using System;
using System.Collections.Generic;
using MarsarahForgeOfPotential.Managers;
using MarsarahForgeOfPotential.Models;
using MarsarahForgeOfPotential.Database;

namespace MarsarahForgeOfPotential.Registry
{
	internal static class EnchantmentRegistry
	{
		private static readonly LogManager log = new LogManager("Enchantment Registry", LogManager.LogLevel.Info);

		public const string FireSpecialization = "fire_specialization";

		private static readonly Dictionary<string, EnchantmentDefinition> Definitions = new Dictionary<string, EnchantmentDefinition>(StringComparer.Ordinal)
		{
			{
				FireSpecialization,
				new ElementalSpecializationDefinition(FireSpecialization, "Fire Specialization", BiomeTier.BlackForest, HitData.DamageType.Fire, 0.20f, 1.30f)
			}
		};

		public static int Count => Definitions.Count;

		public static void Initialize()
		{
			log.Info($"Enchantment registry initialized. Registered enchantments: {Count}.");
		}

		public static bool TryGet(string enchantmentId, out EnchantmentDefinition definition)
		{
			definition = null;

			if (string.IsNullOrEmpty(enchantmentId))
				return false;

			return Definitions.TryGetValue(enchantmentId, out definition);
		}
	}
}
