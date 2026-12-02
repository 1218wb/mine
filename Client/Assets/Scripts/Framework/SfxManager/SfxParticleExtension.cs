using UnityEngine;
using System.Collections;
using System.Collections.Generic;

[ExecuteInEditMode]
public class SfxParticleExtension : MonoBehaviour
{
	public float m_lifetimeToStartDeaccel = 0;
	public float m_lifetimeToStartTraction = 0;
	//public float m_lifetimeToEmitSubParticles = 0;

	public float m_deaccel = 0;
	public float m_tractionSpeed = 1000;
	public Vector2 m_tractionPos = new Vector2(0, 0);
	public ParticleSystem m_subParticleSystem = null;
	public int m_subParticleEmitCount = 1;
	public AudioClip m_spawnSound;
	public AudioClip m_decaySound;

	ParticleSystem.Particle[] m_particles;// = new ParticleSystem.Particle[100];
	float m_localTime = 0;
	float m_spawnSoundTimer = 0;
	float m_decaySoundTimer = 0;
	public float m_soundTimeout = 0.05f;

	UIPanel GetOwnerPanel(Transform transform)
	{
		// 자신이 소속된 SfxCotnainer를 리턴
		Transform t = transform.parent;
		while (t != null)
		{
			UIPanel panel = t.GetComponent<UIPanel>();
			if (panel)
				return panel;
			t = t.parent;
		}
		return null;
	}

	void Start()
	{


	}

	void OnEnable()
	{
	}

	void OnDisable()
	{

	}
	void OnDestroy()
	{

	}

#if UNITY_EDITOR
	void UpdateInEditMode()
	{
		OnUpdate(SfxManager.s_timeDeltaInEditMode);
	}
#endif

	void Update()
	{
		OnUpdate(Time.deltaTime);
	}

	void LateUpdate()
	{

	}

	void OnUpdate(float deltaTime)
	{
		m_localTime += deltaTime;
		m_spawnSoundTimer -= deltaTime;
		m_decaySoundTimer -= deltaTime;

		if (!GetComponent<ParticleSystem>())
			return;

		Vector3 tractionPosV3 = new Vector3(m_tractionPos.x, m_tractionPos.y, 0);//SfxUtil.Z_SFX_PARTICLE_LAYER1);
		Vector3 tractionPosV3L = transform.InverseTransformPoint(tractionPosV3);

		int numParticles = GetComponent<ParticleSystem>().particleCount;
		int particleBufferLength = m_particles==null ? 0 : m_particles.Length;
		if (numParticles > particleBufferLength)
			m_particles = new ParticleSystem.Particle[numParticles];

		numParticles = GetComponent<ParticleSystem>().GetParticles(m_particles);

		float deltaDeaccel = m_deaccel * deltaTime;

		int i;
		for(i=0; i<numParticles; ++i)
		{
			ParticleSystem.Particle p = m_particles[i];
#if UNITY_5_5_OR_NEWER			
			if (p.remainingLifetime == p.startLifetime && m_spawnSound && m_spawnSoundTimer <= 0)
#else
			if (p.lifetime == p.startLifetime && m_spawnSound && m_spawnSoundTimer <= 0)
#endif			
			{
				m_spawnSoundTimer = m_soundTimeout;
				#if ClientViewConst
				ClientViewConst._soundMgrCtrl.OneShotPlay(m_spawnSound);
				#endif
				//SfxUtil.PlaySound(m_spawnSound);
			}
			// 감속 적용
#if UNITY_5_5_OR_NEWER				
			if (p.remainingLifetime < m_lifetimeToStartDeaccel)
#else
			if (p.lifetime < m_lifetimeToStartDeaccel)
#endif			
			{
				Vector3 oldVel = p.velocity;
				float vx = 0;
				float vy = 0;
				float vz = 0;
				if(oldVel.x!=0)
					vx = oldVel.x > 0 ? Mathf.Max(oldVel.x - deltaDeaccel, 0) : Mathf.Min(oldVel.x + deltaDeaccel, 0);
				if (oldVel.y != 0)
					vy = oldVel.y > 0 ? Mathf.Max(oldVel.y - deltaDeaccel, 0) : Mathf.Min(oldVel.y + deltaDeaccel, 0);
				if (oldVel.z != 0)
					vz = oldVel.z > 0 ? Mathf.Max(oldVel.z - deltaDeaccel, 0) : Mathf.Min(oldVel.z + deltaDeaccel, 0);

				p.velocity = new Vector3(vx, vy, vz);
			}

			bool emitSubParticles = false;

			// 끌어당기기 적용
#if UNITY_5_5_OR_NEWER							
			if (p.remainingLifetime < m_lifetimeToStartTraction)
#else
			if (p.lifetime < m_lifetimeToStartTraction)
#endif
			{
				//float time = m_lifetimeToStartTraction - p.lifetime;
				//float timeNorm = Mathf.Min(time / m_tractionSpeed, 1);

				Vector3 diff = tractionPosV3L - p.position;
				float mag = diff.magnitude;
				diff.Normalize();
				if(mag < 40)
					diff *= deltaTime * m_tractionSpeed * mag / 40f;
				else
					diff *= deltaTime * m_tractionSpeed;
				if (mag < 5)
					emitSubParticles = true;

				//p.position = Vector3.Lerp(p.position, tractionPosV3, timeNorm);
				p.position = p.position + diff;

			}

			// 서브파티클 출력
			//if (m_subParticleSystem && p.lifetime!=0 && p.lifetime < m_lifetimeToEmitSubParticles)
#if UNITY_5_5_OR_NEWER			
			if(m_subParticleSystem && emitSubParticles && p.remainingLifetime!=0)
			{
				p.remainingLifetime = 0;
#else
			if(m_subParticleSystem && emitSubParticles && p.lifetime!=0)
			{
				p.lifetime = 0;
#endif				
				m_subParticleSystem.transform.position = tractionPosV3;
				m_subParticleSystem.Emit(m_subParticleEmitCount);
				if (m_decaySound && m_decaySoundTimer <= 0)
				{
					m_decaySoundTimer = m_soundTimeout;
#if ClientViewConst
					if(ClientViewConst._soundMgrCtrl)
						ClientViewConst._soundMgrCtrl.OneShotPlay(m_decaySound);
#endif
				}
			}
			m_particles[i] = p;
		}
		GetComponent<ParticleSystem>().SetParticles(m_particles, numParticles);
	}


}
