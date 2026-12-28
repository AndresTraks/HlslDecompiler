Texture2D color;
RWStructuredBuffer<uint> heads : register(u0);
RWStructuredBuffer<uint2> nodes : register(u1);
RWStructuredBuffer<uint> counter : register(u2);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float3 t0 = color.Load(int3(sv_dispatchthreadid.xy, 0)).xyw;
	if (t0.z < 0.00999999978) return;
	uint t1;
	InterlockedAdd(counter[0], 1, t1);
	if (t1 >= 0x10000) return;
	uint t2;
	InterlockedExchange(heads[sv_dispatchthreadid.y * 1024 + sv_dispatchthreadid.x], t1, t2);
	uint2 t3 = f32tof16(t0.xy);
	nodes[t1] = uint2(t2, t3.x | (t3.y << 16));
}
