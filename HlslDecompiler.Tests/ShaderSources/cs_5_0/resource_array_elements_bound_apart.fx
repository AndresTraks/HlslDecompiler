Texture2D<float> maps[4] : register(t0);
RWBuffer<float> output : register(u0);
RWBuffer<uint> flags[3][2] : register(u1);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	float t0 = maps[1].Load(int3(sv_dispatchthreadid.x, 0, 0)).x;
	output[sv_dispatchthreadid.x] = maps[3].Load(int3(sv_dispatchthreadid.x, 0, 0)).x + t0;
	flags[2][1][sv_dispatchthreadid.x] = sv_dispatchthreadid.x;
}
