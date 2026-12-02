using TMPro;
using UnityEngine;

public class Cube : MonoBehaviour
{
    public bool floor;

    public static Cube start;
    public static Cube end;

    public int gCost;
    public int hCost;

    [SerializeField] private TextMeshPro FCostText;

    public int fCost {
        get {
            return gCost + hCost;
        }
    }

    public Cube parent;

    void OnMouseDown() {
        if (!floor) {
            return;
        }

        if (start == null) {
            start = this;
            ChangeColor(Color.green);
        } else if (end == null && start != this) {
            end = this;
            ChangeColor(Color.red);
        } else if (end != null) {
            start.ChangeColor(Color.white);
            end.ChangeColor(Color.white);

            start = this;
            end = null;

            ChangeColor(Color.green);
        }
    }

    public void ChangeColor(Color color) {
        GetComponent<Renderer>().material.color = color;
    }

    public void showCost() {
        if (floor) {
            FCostText.text = fCost.ToString();
        }
    }

    public void clearCost() {
        FCostText.text = "";
    }
}
