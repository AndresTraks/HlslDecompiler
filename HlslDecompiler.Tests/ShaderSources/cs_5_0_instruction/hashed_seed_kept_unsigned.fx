cbuffer C : register(b0)
{
	float dt;
	float3 gravity;
	uint count;
};

struct Particle
{
	float3 pos;
	float life;
	float3 vel;
	uint seed;
};

RWStructuredBuffer<Particle> particles : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	int4 r1;
	int4 r2;
	int4 r3;
	float4 r4;
	r0.x = (sv_dispatchthreadid.x >= count) ? -1 : 0;
	if (r0.x != 0) {
		return;
	}
	r0 = asint(float4(particles[sv_dispatchthreadid.x].pos, particles[sv_dispatchthreadid.x].life));
	r1 = int4(asint(particles[sv_dispatchthreadid.x].vel), particles[sv_dispatchthreadid.x].seed);
	r2.x = asint(asfloat(r0.w) + -(dt));
	r0.w = (0 >= asfloat(r2.x)) ? -1 : 0;
	r2.z = (uint)r1.w >> 16;
	r2.z = r1.w ^ r2.z;
	r2.z = r2.z * 2146121005;
	r2.w = (uint)r2.z >> 15;
	r2.z = r2.w ^ r2.z;
	r2.z = r2.z * -2073254261;
	r2.w = (uint)r2.z >> 16;
	r3.y = r2.w ^ r2.z;
	r2.zw = r3.yy & int2(1023, 255);
	r3.z = ((uint)r3.y >> 10) & 1023;
	r3.w = (uint)r3.y >> 20;
	r4.xw = (float2)(uint2)r2.zw;
	r4.yz = (float2)(uint2)r3.zw;
	r4.xyz = r4.xyz * float3(0.0009765625, 0.0009765625, 0.0009765625);
	r3.x = asint(r4.w * 0.00392156886 + 1);
	r0.xyz = (r0.www != 0) ? asint(r4.xyz) : r0.xyz;
	r1.xyz = (r0.www != 0) ? int3(0, 0, 0) : r1.xyz;
	r2.y = r1.w;
	r2.xy = (r0.ww != 0) ? r3.xy : r2.xy;
	r1.xyz = asint(gravity.xyz * dt + asfloat(r1.xyz));
	r0.xyz = asint(asfloat(r1.xyz) * dt + asfloat(r0.xyz));
	r0.w = r2.x;
	particles[sv_dispatchthreadid.x].pos = asfloat(r0.xyz);
	particles[sv_dispatchthreadid.x].life = asfloat(r0.w);
	r1.w = r2.y;
	particles[sv_dispatchthreadid.x].vel = asfloat(r1.xyz);
	particles[sv_dispatchthreadid.x].seed = r1.w;
}
