cbuffer C : register(b0)
{
	float dt;
	float3 gravity;
	uint count;
};

StructuredBuffer<float4> particlesIn : register(t0);
RWStructuredBuffer<float4> particlesOut : register(u0);
RWByteAddressBuffer counter : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	float4 r1;
	r0.x = (sv_dispatchthreadid.x >= count) ? -1 : 0;
	if (r0.x != 0) {
		return;
	}
	r0 = asint(particlesIn[sv_dispatchthreadid.x]);
	r1.w = asfloat(r0.w) + -(dt);
	r0.w = (0 >= r1.w) ? -1 : 0;
	if (r0.w != 0) {
		return;
	}
	r1.xyz = gravity.xyz * dt + asfloat(r0.xyz);
	counter.InterlockedAdd(0, 1, r0.x);
	particlesOut[r0.x] = r1;
}
