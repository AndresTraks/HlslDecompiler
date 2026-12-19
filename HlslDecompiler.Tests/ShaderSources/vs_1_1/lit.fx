float4 v;
float4 ambient;

float4 main() : POSITION
{
	float2 t0 = lit(v.x, v.y, v.z).yz;
	return t0.x * ambient + t0.y;
}
