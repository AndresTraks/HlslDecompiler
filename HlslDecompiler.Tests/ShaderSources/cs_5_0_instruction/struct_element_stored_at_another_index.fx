cbuffer C : register(b0)
{
	float dt;
	float3 g;
	uint n;
};

struct P
{
	float3 pos;
	float life;
	float3 vel;
	uint flags;
};

RWStructuredBuffer<P> ps : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 r0;
	float4 r1;
	int r2;
	r0 = float4(ps[sv_dispatchthreadid.x].pos, ps[sv_dispatchthreadid.x].life);
	r1 = float4(ps[sv_dispatchthreadid.x].vel, ps[sv_dispatchthreadid.x].flags);
	r0.xyz = r1.xyz * dt + r0.xyz;
	r2 = sv_dispatchthreadid.x + n;
	ps[r2.x].pos = r0.xyz;
	ps[r2.x].life = r0.w;
	ps[r2.x].vel = r1.xyz;
	ps[r2.x].flags = r1.w;
}
