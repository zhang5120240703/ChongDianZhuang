using UnityEngine;

namespace Scanner
{
	public class DemoWorldScanning : MonoBehaviour
	{
		public enum ScanMode { SCAN_DIR = 0, SCAN_SPH };
		[Header("Parameters")]
		public Scanner.ScannerObject.FxType m_FxType = Scanner.ScannerObject.FxType.FT_None;
		public ScanMode m_ScanMode = ScanMode.SCAN_DIR;
		public GameObject m_Emitter1;
		public GameObject m_Emitter2;
		public GameObject m_Emitter3;
		public Vector4 m_Dir = new Vector4(1, 0, 0, 0);
		[Range(0.1f, 2f)] public float m_Amplitude = 1f;
		[Range(1f, 16f)] public float m_Exp = 3f;
		[Range(2f, 20f)] public float m_Interval = 8f;
		[Range(1f, 32f)] public float m_Speed = 10f;
		public bool m_DistanceFade = false;
		public float m_FadeOutDistance = 9f;
		public float m_FadeInDistance = 8f;
		[Header("Internal")]
		public Scanner.ScannerObject[] m_Fxs;

		Transform m_EmitterTrans1;
		Transform m_EmitterTrans2;
		Transform m_EmitterTrans3;
		MeshRenderer m_EmitterRdr1;
		MeshRenderer m_EmitterRdr2;
		MeshRenderer m_EmitterRdr3;

		void Start()
		{
			if (m_Emitter1 != null)
			{
				m_EmitterTrans1 = m_Emitter1.GetComponent<Transform>();
				m_EmitterRdr1 = m_Emitter1.GetComponent<MeshRenderer>();
			}
			if (m_Emitter2 != null)
			{
				m_EmitterTrans2 = m_Emitter2.GetComponent<Transform>();
				m_EmitterRdr2 = m_Emitter2.GetComponent<MeshRenderer>();
			}
			if (m_Emitter3 != null)
			{
				m_EmitterTrans3 = m_Emitter3.GetComponent<Transform>();
				m_EmitterRdr3 = m_Emitter3.GetComponent<MeshRenderer>();
			}
			m_Fxs = GameObject.FindObjectsOfType<Scanner.ScannerObject>();
			for (int i = 0; i < m_Fxs.Length; i++)
			{
				m_Fxs[i].Initialize();
				m_Fxs[i].EnableKeyword("ALS_POS1");
				m_Fxs[i].DisableKeyword("ALS_POS2");
				m_Fxs[i].DisableKeyword("ALS_POS3");
				m_Fxs[i].DisableKeyword("ALS_POS4");
			}
		}
		void Update()
		{
			for (int i = 0; i < m_Fxs.Length; i++)
			{
				m_Fxs[i].ApplyFx(m_FxType);
				m_Fxs[i].UpdateSelfParameters();
				if (ScanMode.SCAN_DIR == m_ScanMode)
				{
					m_Fxs[i].EnableKeyword("ALS_POS1");
					m_Fxs[i].DisableKeyword("ALS_POS2");
					m_Fxs[i].DisableKeyword("ALS_POS3");
					m_Fxs[i].DisableKeyword("ALS_POS4");

					m_Fxs[i].EnableKeyword("ALS_DIRECTIONAL");
					m_Fxs[i].DisableKeyword("ALS_SPHERICAL");
					m_Fxs[i].DisableKeyword("ALS_DISTANCE_FADE");
					m_Fxs[i].SetMaterialsVector("_LightSweepPos1", m_Dir);
				}
				else if (ScanMode.SCAN_SPH == m_ScanMode)
				{
					m_Fxs[i].DisableKeyword("ALS_POS1");
					m_Fxs[i].DisableKeyword("ALS_POS2");
					m_Fxs[i].EnableKeyword("ALS_POS3");
					m_Fxs[i].DisableKeyword("ALS_POS4");

					m_Fxs[i].EnableKeyword("ALS_SPHERICAL");
					m_Fxs[i].DisableKeyword("ALS_DIRECTIONAL");

					m_Fxs[i].SetMaterialsVector("_LightSweepPos1", m_EmitterTrans1.position);
					m_Fxs[i].SetMaterialsVector("_LightSweepPos2", m_EmitterTrans2.position);
					m_Fxs[i].SetMaterialsVector("_LightSweepPos3", m_EmitterTrans3.position);
					m_Fxs[i].SetMaterialsVector("_LightSweepColor1", m_EmitterRdr1.material.color);
					m_Fxs[i].SetMaterialsVector("_LightSweepColor2", m_EmitterRdr2.material.color);
					m_Fxs[i].SetMaterialsVector("_LightSweepColor3", m_EmitterRdr3.material.color);

					if (m_DistanceFade)
					{
						m_Fxs[i].EnableKeyword("ALS_DISTANCE_FADE");
						m_Fxs[i].SetMaterialsFloat("_FadeOutDistance", m_FadeOutDistance);
						m_Fxs[i].SetMaterialsFloat("_FadeInDistance", m_FadeInDistance);
					}
					else
					{
						m_Fxs[i].DisableKeyword("ALS_DISTANCE_FADE");
					}
				}
				m_Fxs[i].SetMaterialsFloat("_LightSweepAmp", m_Amplitude);
				m_Fxs[i].SetMaterialsFloat("_LightSweepExp", m_Exp);
				m_Fxs[i].SetMaterialsFloat("_LightSweepInterval", m_Interval);
				m_Fxs[i].SetMaterialsFloat("_LightSweepSpeed", m_Speed);
			}
		}
	}
}
