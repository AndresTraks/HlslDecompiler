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
	float t2 = particles[t1].x * damping;
	float t3 = particles[t1].y * damping;
	float t4 = particles[t1].z * damping;
	float t5 = -9.80000019 * dt + t3;
	float t6 = t5 * dt + particles[t0].y;
	float t7 = t6 < 0 ? -0.5 * t5 : t5;
	particles[t0].xyz = float3(t2 * dt + particles[t0].x, t6 < 0 ? -t6 : t6, t4 * dt + particles[t0].z);
	particles[t1].xyz = float3(t2, t7, t4);
}
