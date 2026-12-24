cbuffer C : register(b0)
{
	uint count;
};

StructuredBuffer<float3> points : register(t0);
RWBuffer<float> output : register(u0);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float2 t0 = (float2)sv_dispatchthreadid.xy;
	float t1 = 0;
	for (uint t2 = 0; t2 < count; t2++) {
		float3 t3 = points[t2];
		t1 += length(float3(t3.xy - t0, t3.z));
	}
	output[sv_dispatchthreadid.x] = t1;
}
