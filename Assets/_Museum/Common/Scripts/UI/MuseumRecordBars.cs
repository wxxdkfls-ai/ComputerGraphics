using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace MuseumOfLies.Common
{
    /// <summary>Bars display recorded numerical values only. Missing measurements remain missing.</summary>
    public class MuseumRecordBars : MonoBehaviour
    {
        public string[] keys;
        public string[] labels;
        public Image[] fills;
        public TMP_Text[] values;
        public float width=950;
        void Start()
        {
            var numbers=new float[keys.Length];var present=new bool[keys.Length];float max=.01f;
            for(int i=0;i<keys.Length;i++){
                present[i]=float.TryParse(MuseumSession.Record(keys[i]),NumberStyles.Float,CultureInfo.InvariantCulture,out numbers[i]);
                if(present[i])max=Mathf.Max(max,numbers[i]);
            }
            for(int i=0;i<keys.Length;i++){
                fills[i].gameObject.SetActive(present[i]);fills[i].rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width*Mathf.Max(0,numbers[i])/max);
                values[i].text=labels[i]+": "+(present[i]?numbers[i].ToString("F1",CultureInfo.InvariantCulture)+" s":"미측정");
            }
        }
    }
}
