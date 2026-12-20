Texture2D scene;
StructuredBuffer<uint4> atlas : register(t1);
RWTexture2D<float4> marked : register(u1);
RWBuffer<uint> tiles : register(u2);

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	int t0 = (int)sv_position.x;
	int t1 = (int)sv_position.y;
	float4 t2 = scene.Load(int3(t0, t1, 0)) + marked[int2(t0, t1)] + (float)(atlas[t0].w) + (float)(tiles[t1].x) * sv_position.w;
	marked[int2(t0, t1)] = t2;
	return t2;
}
