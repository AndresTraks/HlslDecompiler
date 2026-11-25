cbuffer c : register(b0)
{
	int f;
	int w;
};

StructuredBuffer<int3> g0 : register(t0);
RWStructuredBuffer<int4> o : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int3 t0 = g0[sv_dispatchthreadid.x + 1];
	int3 t1 = g0[sv_dispatchthreadid.x];
	int3 t2 = (t0 - t1) * w + t1 * 64 + 32 >> 6;
	int3 t3 = 31 * t2;
	int3 t4 = t2 < 0 ? -(-31 * t2 >> 5) : t3 >> 5;
	o[sv_dispatchthreadid.x] = int4(f == 95 ? t3 >> 6 : t4 < 0 ? -t4 | 32768 : t4, 15360);
}
