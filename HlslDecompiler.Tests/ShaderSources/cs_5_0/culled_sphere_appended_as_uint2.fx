cbuffer C : register(b0)
{
	float4 planes[6];
	uint count;
};

StructuredBuffer<float4> spheres : register(t0);
RWByteAddressBuffer counters : register(u0);
AppendStructuredBuffer<uint2> visible : register(u1);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	if (sv_dispatchthreadid.x >= count) return;
	float4 t0 = spheres[sv_dispatchthreadid.x];
	float t1 = -t0.w;
	if (t1 < dot(planes[0], float4(t0.xyz, 1)) && t1 < dot(planes[1], float4(t0.xyz, 1)) && t1 < dot(planes[2], float4(t0.xyz, 1)) && t1 < dot(planes[3], float4(t0.xyz, 1)) && t1 < dot(planes[4], float4(t0.xyz, 1)) && t1 < dot(planes[5], float4(t0.xyz, 1))) {
		uint t2;
		counters.InterlockedAdd(0, 1, t2);
		visible.Append(uint2(sv_dispatchthreadid.x, t2));
	}
}
