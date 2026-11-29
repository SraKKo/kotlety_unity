using UnityEngine;
namespace RetyKotlety {
// Finalize after PlayerController.Start initializes its presentation and equips the pan.
[DefaultExecutionOrder(100)]
public sealed class ClassLoadoutApplied : MonoBehaviour {
 public FoodKind StartingWeapon;
 void Start(){var player=GetComponent<PlayerController>();if(player)player.Equip(StartingWeapon);}
}
}
