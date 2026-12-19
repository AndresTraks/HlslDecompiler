cbuffer Overlay : register(b0)
{
	float2 cellSize;
	float lineWidth;
};

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float t0 = fmod(abs(texcoord.x), cellSize.x);
	float t1 = fmod(abs(texcoord.y), cellSize.y);
	float t2 = saturate(min(min(t0, cellSize.x - t0), min(t1, cellSize.y - t1)) / lineWidth);
	return 1 - t2;
}
