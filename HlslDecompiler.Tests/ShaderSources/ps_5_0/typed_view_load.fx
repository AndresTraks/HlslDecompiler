Texture2D scene;
StructuredBuffer<uint4> atlas : register(t1);
RWTexture2D<float4> marked : register(u1);
RWBuffer<uint> tiles : register(u2);

float4 main(noperspective float4 sv_position : SV_Position) : SV_Target
{
	int2 t0 = (int2)sv_position.xy;
	float4 t1 = scene.Load(int3(t0, 0)) + marked[t0] + (float)(atlas[t0.x].w) + (float)(tiles[t0.y]) * sv_position.w;
	marked[t0] = t1;
	return t1;
}
