using UnityEngine;

namespace FamilyPortrait.Enemies
{
    [CreateAssetMenu(menuName = "Family Portrait/Childhood II Enemy Roster")]
    public sealed class ChildhoodIIEnemyRoster : ScriptableObject
    {
        public const string ResourcePath = "ChildhoodII/ChildhoodIIEnemies";
        [SerializeField] private Stage02Enemy[] prefabs = System.Array.Empty<Stage02Enemy>();
        public Stage02Enemy[] Prefabs => prefabs;
    }
}
