Texture2D<float> maps[4] : register(t0);
RWBuffer<float> output : register(u0);
RWBuffer<uint> flags[3][2] : register(u1);

[numthreads(8, 1, 1)]
void main(uint3 sv_dispatchthreadid : SV_DispatchThreadID)
{
	int4 r0;
	float r1;
	r0.x = sv_dispatchthreadid.x;
	r0.yzw = int3(0, 0, 0);
	r1 = maps[1].Load(r0.xww).x;
	r0.x = asint(maps[3].Load(r0.xyz).x);
	r0.x = asint(asfloat(r0.x) + r1.x);
	output[sv_dispatchthreadid.x] = asfloat(r0.x);
	flags[2][1][sv_dispatchthreadid.x] = sv_dispatchthreadid.x;
}
