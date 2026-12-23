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
	float4 r0;
	int4 r1;
	r0 = float4(src[sv_dispatchthreadid.x].pos, src[sv_dispatchthreadid.x].life);
	r1 = int4(asint(src[sv_dispatchthreadid.x].vel), src[sv_dispatchthreadid.x].flags);
	r0.xyz = asfloat(r1.xyz) * dt + r0.xyz;
	dst[sv_dispatchthreadid.x].pos = r0.xyz;
	dst[sv_dispatchthreadid.x].life = r0.w;
	r1.w = r1.w ^ 2;
	dst[sv_dispatchthreadid.x].vel = asfloat(r1.xyz);
	dst[sv_dispatchthreadid.x].flags = r1.w;
}
