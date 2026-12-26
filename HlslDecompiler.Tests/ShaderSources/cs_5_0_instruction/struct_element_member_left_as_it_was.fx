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

RWStructuredBuffer<Particle> srcPool : register(u0);
RWStructuredBuffer<Particle> dstPool : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 r0;
	float3 r1;
	float4 r2;
	float4 r3;
	r0 = float4(dstPool[sv_dispatchthreadid.x].pos, dstPool[sv_dispatchthreadid.x].life);
	r1 = dstPool[sv_dispatchthreadid.x].vel;
	r2 = float4(srcPool[sv_dispatchthreadid.x].pos, srcPool[sv_dispatchthreadid.x].life);
	r0.xyz = r0.xyz + -(r2.xyz);
	r3.w = max(r0.w, r2.w);
	r3.xyz = blend * r0.xyz + r2.xyz;
	dstPool[sv_dispatchthreadid.x].pos = r3.xyz;
	dstPool[sv_dispatchthreadid.x].life = r3.w;
	r0.xyz = srcPool[sv_dispatchthreadid.x].vel;
	r1 = -(r0.xyz) + r1.xyz;
	r0.xyz = blend * r1.xyz + r0.xyz;
	dstPool[sv_dispatchthreadid.x].vel = r0.xyz;
}
