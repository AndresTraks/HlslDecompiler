cbuffer C : register(b0)
{
	float dt;
};

struct P
{
	float3 pos;
	float life;
	float3 vel;
	uint flags;
};

StructuredBuffer<P> src : register(t0);
RWStructuredBuffer<P> dst : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	P t0 = src[sv_dispatchthreadid.x];
	t0.pos = t0.vel * dt + t0.pos;
	t0.flags = t0.flags ^ 2;
	dst[sv_dispatchthreadid.x] = t0;
}
