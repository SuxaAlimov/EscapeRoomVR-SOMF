using UnityEditor;
using UnityEngine;
using UnityEngine.Assertions;

public static class FragmentInventoryValidation
{
    [MenuItem("Escape Room/Validate fragment counter")]
    public static void Validate()
    {
        GameObject probe=new GameObject("Fragment_Counter_Check");probe.hideFlags=HideFlags.HideAndDontSave;
        try
        {
            FragmentInventory fragments=probe.AddComponent<FragmentInventory>();
            PlayerInventory pocket=probe.AddComponent<PlayerInventory>();
            int completed=0;fragments.Completed+=()=>completed++;
            pocket.AddKey(CarKeyPickup.InventoryID);
            Assert.IsTrue(pocket.HasKey(CarKeyPickup.InventoryID));
            Assert.IsFalse(fragments.AddFragment(CarKeyPickup.InventoryID));
            Assert.AreEqual(0,fragments.GetFragmentCount());
            for(int i=0;i<5;i++)Assert.IsTrue(fragments.AddFragment("GoldenPart"+i));
            Assert.IsFalse(fragments.AddFragment("GoldenPart0"));
            Assert.IsFalse(fragments.AddFragment(CarKeyPickup.InventoryID));
            Assert.IsFalse(fragments.AddFragment("GoldenPart6"));
            Assert.AreEqual(5,fragments.GetFragmentCount());Assert.AreEqual(0,completed);
            Assert.IsTrue(fragments.AddFragment("GoldenPart5"));
            Assert.IsFalse(fragments.AddFragment("GoldenPart5"));
            Assert.AreEqual(6,fragments.GetFragmentCount());Assert.AreEqual(1,completed);
            Debug.Log("Fragment counter check passed: car key is separate, six unique quest parts complete the key exactly once.");
        }
        finally{Object.DestroyImmediate(probe);}
    }
}
