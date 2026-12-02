using UnityEngine;
using System.Collections;

public class SfxAnimEvent_PlayParticle : MonoBehaviour
{
	public Object particle;
	public float timeout = 0;

	void Start()
	{
		if (!particle)
		{
			FrDebug.Log("SfxAnimEvent_PlayParticle - no particle");
			Destroy(gameObject);
			return;
		}

		GameObject go = Instantiate(particle) as GameObject;
		if (!go)
		{
			FrDebug.Log("SfxAnimEvent_PlayParticle - failed to create");
			Destroy(gameObject);
			return;
		}
		if(go.GetComponent<ParticleSystem>()==null) {
			FrDebug.Log("SfxAnimEvent_PlayParticle - no particleSystem found");
			Destroy(gameObject);
			Destroy(go);
			return;
		}
		Camera cam = SfxManager.Instance.FindCamera();
		go.transform.parent = cam.transform;
		go.transform.position = transform.position;

		SfxParticleNode term = go.AddComponent<SfxParticleNode>();
		term._timeout = timeout;
		Destroy(gameObject);
	}

	void OnDestroy()
	{
		FrDebug.Log("Playparticle OnDestroy");
	}
}

