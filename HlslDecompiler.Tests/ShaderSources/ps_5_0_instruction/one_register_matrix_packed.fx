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
	float4 o;

	o.x = transpose(narrow)[0].y + x;
	o.y = y;
	o.zw = float2(transpose(wide)[1], z);

	return o;
}
