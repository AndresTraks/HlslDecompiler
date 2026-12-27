cbuffer C : register(b0)
{
	float dt;
	float damping;
};

RWStructuredBuffer<float4> particles : register(u0);

[numthreads(32, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	uint t0 = sv_dispatchthreadid.x * 2;
	uint t1 = t0 + 1;
	float3 t2 = particles[t1].xyz * damping;
	float t3 = -9.80000019 * dt + t2.y;
	float t4 = t3 * dt + particles[t0].y;
	float t5 = t4 < 0 ? -0.5 * t3 : t3;
	particles[t0].xyz = float3(t2.x * dt + particles[t0].x, t4 < 0 ? -t4 : t4, t2.z * dt + particles[t0].z);
	particles[t1].xyz = float3(t2.x, t5, t2.z);
}
