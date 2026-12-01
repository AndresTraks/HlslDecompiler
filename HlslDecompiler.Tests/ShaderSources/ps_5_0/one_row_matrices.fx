row_major float1x2 b;
float1x3 a;

float4 main(float4 v : V) : SV_Target
{
	return float4(v.x * transpose(a)[0], v.x * transpose(a)[1], v.x * transpose(a)[2], dot(v.yy * b[0], v.zw));
}
