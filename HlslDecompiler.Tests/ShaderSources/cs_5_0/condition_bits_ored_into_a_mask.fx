Texture2D normals;
RWTexture2D<uint> mask : register(u0);
RWStructuredBuffer<uint> flags : register(u1);

[numthreads(8, 8, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float3 t0 = normals.Load(int3(sv_dispatchthreadid.xy, 0)).xyz;
	int t1 = t0.y > 0.5 ? (t0.x > 0.5 ? 1 : 0) | 2 : t0.x > 0.5 ? 1 : 0;
	int t2 = t0.z > 0.5 ? t1 + 4 : t1;
	if (t2 != 0) {
		InterlockedOr(mask[sv_dispatchthreadid.xy >> 1], t2 << ((sv_dispatchthreadid.x << 2) & 4) + ((sv_dispatchthreadid.y << 3) & 8));
		InterlockedOr(flags[0], t2);
	}
	uint t3;
	InterlockedAnd(flags[1], ~t2, t3);
	InterlockedXor(flags[2], t3);
}
