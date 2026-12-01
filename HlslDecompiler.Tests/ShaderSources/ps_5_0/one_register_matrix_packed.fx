cbuffer Params : register(b0)
{
	float x;
	float2x1 narrow;
	float y;
	float1x2 wide;
	float z;
};

float4 main() : SV_Target
{
	return float4(x + narrow[1][0], y, transpose(wide)[1], z);
}
