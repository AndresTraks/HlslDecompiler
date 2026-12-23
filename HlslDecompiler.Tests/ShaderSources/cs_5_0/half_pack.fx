float4 k;

StructuredBuffer<float2> input : register(t0);
RWStructuredBuffer<uint> packed : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float2 t0 = input[sv_dispatchthreadid.x];
	uint2 t1 = f32tof16(t0 * k.x);
	packed[sv_dispatchthreadid.x] = t1.x | (t1.y << 16);
}
