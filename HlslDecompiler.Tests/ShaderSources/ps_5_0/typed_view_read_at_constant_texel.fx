RWTexture2D<float4> history : register(u1);

float4 main(float4 color : COLOR) : SV_Target
{
	return color * history[int2(0, 0)] + history[int2(3, 2)];
}
