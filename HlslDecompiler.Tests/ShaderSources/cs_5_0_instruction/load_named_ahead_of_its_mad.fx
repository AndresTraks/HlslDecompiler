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
	int4 r0;
	float3 r1;
	r0.xyz = asint(ps[sv_dispatchthreadid.x].vel);
	r0.w = sv_dispatchthreadid.x + n;
	r1 = ps[r0.w].vel;
	r0.xyz = asint(r1.xyz * dt + asfloat(r0.xyz));
	r1 = -(asfloat(r0.xyz)) * dt + r1.xyz;
	ps[sv_dispatchthreadid.x].vel = asfloat(r0.xyz);
	ps[r0.w].vel = r1.xyz;
}
