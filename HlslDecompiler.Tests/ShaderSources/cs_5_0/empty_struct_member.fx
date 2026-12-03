struct Marker
{
};

struct Particle
{
	float3 position;
	Marker tag;
	float life;
};

StructuredBuffer<Particle> particles : register(t0);
RWStructuredBuffer<float> lives : register(u0);

[numthreads(4, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = particles[sv_dispatchthreadid.x].life;
	float t1 = particles[sv_dispatchthreadid.x].position.y;
	lives[sv_dispatchthreadid.x] = t0 + t1;
}
