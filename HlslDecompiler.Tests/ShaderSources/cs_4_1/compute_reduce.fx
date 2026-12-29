cbuffer cb : register(b0)
{
	uint count;
	float4 k;
};

StructuredBuffer<float4> input : register(t0);
RWStructuredBuffer<float4> output : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float4 t0 = 0;
	for (uint i = 0; i < count; i++) {
		t0 += input[i] * k;
	}
	output[sv_dispatchthreadid.x] = t0 / (float)max(count, 1);
}
