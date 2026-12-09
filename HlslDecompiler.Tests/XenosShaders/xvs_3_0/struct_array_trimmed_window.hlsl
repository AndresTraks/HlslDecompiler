struct struct1
{
	float4 a;
	float4 b;
	float4 c;
	float4 d;
};

struct1 items[3];

float4 main(float3 position : POSITION) : POSITION
{
	return (items[1].a - position.xyzz) * items[1].b + items[2].a + (items[0].a - position.xyzz) * items[0].b;
}
