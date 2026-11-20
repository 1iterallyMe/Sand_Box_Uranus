using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter))]
public class RadiationParticleTester : MonoBehaviour
{
    [Header("Скорость и разброс")]
    [Range(0.1f, 100f)] public float speed = 10f;          
    [Range(0f, 180f)]   public float spreadAngle = 45f;    

    [Header("Поток")]
    [Range(1, 5000)]  public int   particlesPerSecond = 300;
    [Range(0.1f, 30f)] public float particleLifeTime = 3f;
    public enum Shape { Omnidirectional, Cone, Beam }
    public Shape shape = Shape.Omnidirectional;

    [Header("Визуал")]
    public Material particleMaterial;   
    [Range(0.01f, 0.5f)] public float particleScale = 0.1f;
    [Range(1, 1023)] public int maxPerBatch = 1023;

    private struct P
    {
        public Vector3 pos;
        public Vector3 vel;
        public float life;
        public float maxLife;
    }

    private readonly List<P> _particles = new List<P>(8192);
    private float _spawnAcc;
    private Mesh _mesh;
    private Material _mat;
    private Matrix4x4[] _batch;

    private void Awake()
    {
        // Берем меш сферы (модель частицы)
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _mesh = tmp.GetComponent<MeshFilter>().sharedMesh;
        Destroy(tmp);

        if (particleMaterial != null)
        {
            _mat = particleMaterial;
        }
        else
        {
            // Пытаемся найти подходящий шейдер (URP, Built-in или Unlit)
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) shader = Shader.Find("Standard");
            
            _mat = new Material(shader);
            _mat.color = new Color(0.4f, 1f, 0.2f); // Зеленый цвет радиации
        }

        _batch = new Matrix4x4[maxPerBatch];
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        // 1) Спавн
        _spawnAcc += particlesPerSecond * dt;
        int count = Mathf.FloorToInt(_spawnAcc);
        _spawnAcc -= count;
        
        for (int i = 0; i < count; i++) 
        {
            SpawnOne();
        }

        // 2) Обновление
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            P p = _particles[i]; // Исправлено: явное присвоение
            p.life -= dt;
            
            if (p.life <= 0f) 
            { 
                _particles.RemoveAt(i); 
                continue; 
            }
            
            p.pos += p.vel * dt;
            _particles[i] = p;
        }

        // 3) Отрисовка
        Draw();
    }

    private void SpawnOne()
    {
        Vector3 dir = Vector3.forward;

        switch (shape)
        {
            case Shape.Omnidirectional:
                dir = Random.onUnitSphere;
                break;

            case Shape.Cone:
            {
                float half = spreadAngle * Mathf.Deg2Rad * 0.5f;
                float cosMax = Mathf.Cos(half);
                float cosT = Random.Range(cosMax, 1f);
                float sinT = Mathf.Sqrt(1f - cosT * cosT);
                float phi = Random.Range(0f, Mathf.PI * 2f);
                
                Vector3 localDir = new Vector3(sinT * Mathf.Cos(phi), sinT * Mathf.Sin(phi), cosT);
                dir = transform.rotation * localDir;
                break;
            }

            case Shape.Beam:
            {
                float half = spreadAngle * Mathf.Deg2Rad * 0.5f;
                Vector2 d = Random.insideUnitCircle * Mathf.Tan(half);
                Vector3 localDir = new Vector3(d.x, d.y, 1f).normalized;
                dir = transform.rotation * localDir;
                break;
            }
        }

        float life = particleLifeTime * Random.Range(0.8f, 1.2f);
        
        P newParticle = new P(); // Исправлено: явное создание
        newParticle.pos = transform.position;
        newParticle.vel = dir * speed;
        newParticle.life = life;
        newParticle.maxLife = life;
        
        _particles.Add(newParticle);
    }

    private void Draw()
    {
        if (_mesh == null || _mat == null || _particles.Count == 0) return;

        int total = _particles.Count;
        for (int start = 0; start < total; start += maxPerBatch)
        {
            int n = Mathf.Min(maxPerBatch, total - start);
            
            for (int i = 0; i < n; i++)
            {
                P p = _particles[start + i];
                float t = 1f - (p.life / p.maxLife);
                float scale = particleScale * Mathf.Lerp(1f, 0.2f, t); // Затухание
                
                Quaternion rot = Quaternion.identity; // Исправлено
                if (p.vel.sqrMagnitude > 0.0001f)
                {
                    rot = Quaternion.LookRotation(p.vel);
                }
                
                _batch[i] = Matrix4x4.TRS(p.pos, rot, Vector3.one * scale);
            }

            // Отрисовка пачки
            Graphics.DrawMeshInstanced(
                _mesh, 0, _mat, _batch, n,
                null, UnityEngine.Rendering.ShadowCastingMode.Off, false);
        }
    }
}
