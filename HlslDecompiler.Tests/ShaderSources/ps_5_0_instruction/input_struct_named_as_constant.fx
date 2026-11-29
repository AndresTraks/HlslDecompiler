float i;

struct PS_IN
{
	float4 a : A;
	float4 b : B;
};

float4 main(PS_IN i_) : SV_Target
{
	float4 o;

	o = i_.a * i + i_.b;

	return o;
}
