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
	if (sv_dispatchthreadid.x >= count) return;
	float4 t0 = particlesIn[sv_dispatchthreadid.x];
	float t1 = t0.w - dt;
	if (t1 <= 0) return;
	uint t2;
	counter.InterlockedAdd(0, 1, t2);
	particlesOut[t2] = float4(dt * gravity + t0.xyz, t1);
}
