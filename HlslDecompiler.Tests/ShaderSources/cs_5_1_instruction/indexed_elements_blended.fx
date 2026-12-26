cbuffer Sim : register(b0)
{
	float blend;
	uint src;
	uint dst;
};

struct Particle
{
	float3 pos;
	float life;
	float3 vel;
	float size;
};

RWStructuredBuffer<Particle> pools[3] : register(u0, space2);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	float4 r1;
	float4 r2;
	float4 r3;
	float4 r4;
	r0.xw = int2(src, dst);
	r1 = float4(pools[r0.x][sv_dispatchthreadid.x].pos, pools[r0.x][sv_dispatchthreadid.x].life);
	r0.xyz = asint(pools[r0.x][sv_dispatchthreadid.x].vel);
	r2 = float4(pools[r0.w][sv_dispatchthreadid.x].pos, pools[r0.w][sv_dispatchthreadid.x].life);
	r3 = float4(pools[r0.w][sv_dispatchthreadid.x].vel, pools[r0.w][sv_dispatchthreadid.x].size);
	r2.xyz = -(r1.xyz) + r2.xyz;
	r4.xyz = blend * r2.xyz + r1.xyz;
	r1.xyz = -(asfloat(r0.xyz)) + r3.xyz;
	r3.xyz = blend * r1.xyz + asfloat(r0.xyz);
	r4.w = max(r1.w, r2.w);
	pools[r0.w][sv_dispatchthreadid.x].pos = r4.xyz;
	pools[r0.w][sv_dispatchthreadid.x].life = r4.w;
	pools[r0.w][sv_dispatchthreadid.x].vel = r3.xyz;
	pools[r0.w][sv_dispatchthreadid.x].size = r3.w;
}
