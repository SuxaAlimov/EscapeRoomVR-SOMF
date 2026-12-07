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
            for(int i=0;i<QuestKeyFlow.TotalFragments-1;i++)Assert.IsTrue(fragments.AddFragment("GoldenPart"+i));
            Assert.IsFalse(fragments.AddFragment("GoldenPart0"));
            Assert.IsFalse(fragments.AddFragment(CarKeyPickup.InventoryID));
            Assert.IsFalse(fragments.AddFragment("GoldenPart10"));
            Assert.IsFalse(fragments.AddFragment("GoldenPart-1"));
            Assert.IsFalse(fragments.AddFragment("GoldenPart01"));
            Assert.IsFalse(fragments.AddFragment(null));
            Assert.AreEqual(9,fragments.GetFragmentCount());Assert.AreEqual(0,completed);
            Assert.IsTrue(fragments.AddFragment("GoldenPart9"));
            Assert.IsFalse(fragments.AddFragment("GoldenPart9"));
            Assert.AreEqual(10,fragments.GetFragmentCount());Assert.AreEqual(1,completed);
            Debug.Log("Fragment counter check passed: car key is separate, ten unique quest parts complete the key exactly once.");
        }
        finally{Object.DestroyImmediate(probe);}
    }
}
