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

RWStructuredBuffer<P> ps : register(u0);
AppendStructuredBuffer<P> alive : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	float4 r2;
	r0 = asint(float4(ps[sv_dispatchthreadid.x].pos, ps[sv_dispatchthreadid.x].life));
	r1 = int4(asint(ps[sv_dispatchthreadid.x].vel), ps[sv_dispatchthreadid.x].flags);
	r1.y = asint(-(dt) * 9.80000019 + asfloat(r1.y));
	r2.xyz = asfloat(r1.xyz) * dt + asfloat(r0.xyz);
	r2.w = asfloat(r0.w) + -(dt);
	r0.x = (r2.w < 0) ? -1 : 0;
	r0.x = r0.x & 2;
	r1.w = r0.x | r1.w;
	ps[sv_dispatchthreadid.x].pos = r2.xyz;
	ps[sv_dispatchthreadid.x].life = r2.w;
	ps[sv_dispatchthreadid.x].vel.y = asfloat(r1.y);
	ps[sv_dispatchthreadid.x].flags = r1.w;
	r0.x = (0 < r2.w) ? -1 : 0;
	if (r0.x != 0) {
		P appended0;
		appended0.pos = r2.xyz;
		appended0.life = r2.w;
		appended0.vel = asfloat(r1.xyz);
		appended0.flags = r1.w;
		alive.Append(appended0);
	}
}
