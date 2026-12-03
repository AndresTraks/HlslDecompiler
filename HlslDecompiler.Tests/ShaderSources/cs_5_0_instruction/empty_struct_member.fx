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
	float2 r0;
	r0.x = particles[sv_dispatchthreadid.x].life;
	r0.y = particles[sv_dispatchthreadid.x].position.y;
	r0.x = r0.y + r0.x;
	lives[sv_dispatchthreadid.x] = r0.x;
}
